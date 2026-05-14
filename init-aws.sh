awslocal stepfunctions create-state-machine \
    --name "ReconciliationSaga" \
    --definition file:///scripts/reconciliation-saga.json \
    --role-arn "arn:aws:iam::000000000000:role/service-role/MyRole"