#!/bin/bash
curl -X POST http://localhost:5005/elsa/api/users \
  -H "Content-Type: application/json" \
  -H "Authorization: ApiKey very-secure-signing-key-for-dev-only-12345" \
  -d '{
    "name": "admin",
    "password": "password",
    "roles": ["Administrator"]
  }'

