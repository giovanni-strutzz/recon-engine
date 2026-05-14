using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Amazon.SQS;
using Amazon.SQS.Model;
using Amazon.StepFunctions;
using Amazon.StepFunctions.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;

namespace Fintech.Reconciliation.Worker;

public class S3TriggerWorker : BackgroundService
{
    private readonly ILogger<S3TriggerWorker> _logger;
    private readonly IAmazonSQS _sqsClient;
    private readonly IAmazonStepFunctions _sfnClient;
    private readonly IConfiguration _configuration;

    public S3TriggerWorker(ILogger<S3TriggerWorker> logger, IAmazonSQS sqsClient, IAmazonStepFunctions sfnClient, IConfiguration configuration)
    {
        _logger = logger;
        _sqsClient = sqsClient;
        _sfnClient = sfnClient;
        _configuration = configuration;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Conciliation Worker Started: {WorkerName}", nameof(S3TriggerWorker));
        
        var queueUrl = _configuration["AWS:SQS:QueueUrl"];
        var stateMachineArn = _configuration["AWS:StepFunctions:StateMachineArn"];

        if (string.IsNullOrEmpty(queueUrl) || string.IsNullOrEmpty(stateMachineArn))
        {
            _logger.LogCritical("Configurações da AWS (QueueUrl ou StateMachineArn) não foram encontradas!");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var receivedRequest = new ReceiveMessageRequest
                {
                    QueueUrl = queueUrl,
                    MaxNumberOfMessages = 10,
                    WaitTimeSeconds = 20
                };
                
                var response = await _sqsClient.ReceiveMessageAsync(receivedRequest, stoppingToken);

                foreach (var message in response.Messages)
                {
                    try 
                    {
                        using var document = JsonDocument.Parse(message.Body);
                        
                        // Navegação segura para extrair a Key do arquivo
                        if (!TryGetFileKey(document, out var fileKey))
                        {
                            _logger.LogWarning("Mensagem SQS ignorada: Estrutura S3 não encontrada no Body: {Body}", message.Body);
                            await _sqsClient.DeleteMessageAsync(queueUrl, message.ReceiptHandle, stoppingToken);
                            continue;
                        }

                        _logger.LogInformation("Arquivo detectado! Iniciando SAGA para: {File}", fileKey);

                        var startRequest = new StartExecutionRequest
                        {
                            StateMachineArn = stateMachineArn,
                            Name = $"Recon-{Guid.NewGuid()}",
                            Input = JsonSerializer.Serialize(new
                            {
                                FileName = fileKey,
                                Timestamp = DateTime.UtcNow
                            })
                        };
                        
                        var executionResponse = await _sfnClient.StartExecutionAsync(startRequest, stoppingToken);
                        _logger.LogInformation("SAGA Started! Execution ARN: {Arn}", executionResponse.ExecutionArn);
                        
                        await _sqsClient.DeleteMessageAsync(queueUrl, message.ReceiptHandle, stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Erro ao processar a mensagem individual {MessageId}", message.MessageId);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro crítico no loop de recebimento do SQS");
                await Task.Delay(5000, stoppingToken);
            }
        }
    }
    private bool TryGetFileKey(JsonDocument document, out string fileKey)
    {
        fileKey = string.Empty;
        try
        {
            var root = document.RootElement;
            if (root.TryGetProperty("Records", out var records) && records.GetArrayLength() > 0)
            {
                var s3 = records[0].GetProperty("s3");
                var s3Object = s3.GetProperty("object");
                fileKey = s3Object.GetProperty("key").GetString() ?? string.Empty;
                return !string.IsNullOrEmpty(fileKey);
            }
        }
        catch { /* Ignora erro de propriedade não encontrada */ }
        
        return false;
    }
}