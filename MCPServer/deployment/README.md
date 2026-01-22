# Deployment Configuration

This folder contains all deployment-related configuration files for the TimeZone MCP Server.

## Files

### AWS Lambda
- **template.yaml** - AWS SAM template for CloudFormation stack deployment
- **samconfig.toml** - SAM CLI configuration with region (ap-south-1) and stack settings
- **aws-lambda-tools-defaults.json** - AWS Lambda deployment defaults

### Docker
- **Dockerfile** - Multi-stage Docker image for local/production deployment
- **Dockerfile.lambda** - AWS Lambda-specific Docker image (uses public.ecr.aws/lambda/dotnet:8)
- **docker-compose.yml** - Local development environment with Prometheus and Grafana

### Monitoring
- **prometheus.yml** - Prometheus monitoring configuration for metrics scraping

## AWS Lambda Deployment

### Current Deployment
- **Stack Name**: TimeZone-MCP-Server
- **Region**: ap-south-1 (Mumbai)
- **Function Name**: TimeZone-MCP-Server-MCPServerFunction-6PlJmV1xfKsz
- **API Gateway**: https://f4y59tb0yd.execute-api.ap-south-1.amazonaws.com
- **Runtime**: .NET 8 (dotnet8)
- **Handler**: MCPServer::MCPServer.LambdaEntryPoint::FunctionHandlerAsync

### Prerequisites
```powershell
# Install AWS SAM CLI
# https://docs.aws.amazon.com/serverless-application-model/latest/developerguide/install-sam-cli.html

# Configure AWS credentials for ap-south-1 region
aws configure
# Set region to: ap-south-1
```

### Deploy
```powershell
# Navigate to deployment folder
cd MCPServer/deployment

# Build
sam build

# Deploy (first time with guided setup)
sam deploy --guided

# Deploy (subsequent deployments)
sam deploy

# Deploy with parameter overrides
sam deploy --parameter-overrides ApiKeyEnv="your-custom-api-key"
```

### Environment Variables
The SAM template uses **Parameters** for configuration (see `template.yaml`):

**ApiKeyEnv** - API Key for authentication (default: `dev-api-key-12345`)
```yaml
parameter_overrides = "ApiKeyEnv=\"your-api-key-here\""
```

**HolidaysJson** - Holiday configuration in new format with date ranges and timezones:
```json
{
  "US": [{"start": "2026-01-01T00:00:00-05:00", "end": "2026-01-01T23:59:59-05:00"}],
  "UK": [{"start": "2026-12-25T00:00:00+00:00", "end": "2026-12-25T23:59:59+00:00"}],
  "AU": [{"start": "2026-12-25T00:00:00+11:00", "end": "2026-12-25T23:59:59+11:00"}]
}
```

### Update Lambda Environment Variables
```powershell
# Using AWS CLI (requires lambda:UpdateFunctionConfiguration permission)
aws lambda update-function-configuration `
  --function-name TimeZone-MCP-Server-MCPServerFunction-6PlJmV1xfKsz `
  --environment "Variables={HOLIDAYS='{\"US\":[{\"start\":\"2026-01-01T00:00:00-05:00\",\"end\":\"2026-01-01T23:59:59-05:00\"}]}',ApiKeys__Keys__0='your-api-key'}" `
  --region ap-south-1
```

## Docker Deployment

### Build
```powershell
# From deployment folder
docker build -f Dockerfile -t timezone-helper-mcp:latest ..

# Or specify full context path
docker build -f MCPServer/deployment/Dockerfile -t timezone-helper-mcp:latest MCPServer/
```

### Run Standalone Container
```powershell
docker run -p 5000:8080 `
  -e ASPNETCORE_ENVIRONMENT=Development `
  -e ASPNETCORE_URLS=http://+:8080 `
  -e HOLIDAYS='{"US":[{"start":"2026-01-01T00:00:00-05:00","end":"2026-01-01T23:59:59-05:00"}]}' `
  -e ApiKeys__Keys__0='your-api-key' `
  timezone-helper-mcp:latest
```
 (Alternative)

SAM uses `Dockerfile.lambda` automatically when building. For manual container deployment:

### Build Lambda Container
```powershell
# From MCPServer folder
docker build -f deployment/Dockerfile.lambda -t mcpserver-lambda:latest .
```

### Test Locally with Lambda Runtime
```powershell
docker run -p 9000:8080 `
  -e HOLIDAYS='{"US":[{"start":"2026-01-01T00:00:00-05:00","end":"2026-01-01T23:59:59-05:00"}]}' `
  -e ApiKeys__Keys__0='your-api-key' `
  mcpserver-lambda:latest

# Test with curl (in another terminal)
curl -X POST "http://localhost:9000/2015-03-31/functions/function/invocations" `
  -d '{"httpMethod":"GET","path":"/health","headers":{},"body":null}'
```

### Push to ECR & Deploy (Manual)
```powershell
# Set variables
$AWS_ACCOUNT_ID = "979779072012"
$AWS_REGION = "ap-south-1"
$REPO_NAME = "timezone-mcp-server"

# Login to ECR
aws ecr get-login-password --region $AWS_REGION | `
  docker login --username AWS --password-stdin "$AWS_ACCOUNT_ID.dkr.ecr.$AWS_REGION.amazonaws.com"

# Create ECR repository (first time only)
aws ecr create-repository --repository-name $REPO_NAME --region $AWS_REGION

# Tag image
docker tag mcpserver-lambda:latest "$AWS_ACCOUNT_ID.dkr.ecr.$AWS_REGION.amazonaws.com/$REPO_NAME:latest"

# Push to ECR
docker push "$AWS_ACCOUNT_ID.dkr.ecr.$AWS_REGION.amazonaws.com/$REPO_NAME:latest"

# Update Lambda function
aws lambda update-function-code `
  --function-name TimeZone-MCP-Server-MCPServerFunction-6PlJmV1xfKsz `
  --image-uri "$AWS_ACCOUNT_ID.dkr.ecr.$AWS_REGION.amazonaws.com/$REPO_NAME:latest" `
  --region $AWS_REGION
```

**Note**: SAM deployment is recommended over manual container deployment.e HOLIDAYS='[{"date":"2026-12-25","country":"US","name":"Christmas"}]' `
  -e ApiKey='your-api-key' `
  mcpserver-lambda:latest
```

### Metrics Endpoint
Prometheus metrics available at `/metrics` endpoint (if enabled in application).

### Using Docker Compose
The included `docker-compose.yml` provides a complete monitoring stack:

```powershell
# Start monitoring stack
docker-compose up -d

# Access services
# Prometheus: http://localhost:9090
# Grafana: http://localhost:3000 (admin/admin)
# MCP Server Metrics: http://localhost:5000/metrics
```

### Standalone Prometheus
```powershell
docker run -p 9090:9090 `
  -v ${PWD}/prometheus.yml:/etc/prometheus/prometheus.yml `
  prom/prometheus
```

## Configuration Files

### samconfig.toml
- Stack name: `TimeZone-MCP-Server`
- Region: `ap-south-1`
- S3 bucket: Auto-resolved by SAM
- Capabilities: `CAPABILITY_IAM`

### template.yaml
- Runtime: `dotnet8` (.NET 8)
- Memory: 512 MB
- Timeout: 30 seconds
- Handler: `MCPServer::MCPServer.LambdaEntryPoint::FunctionHandlerAsync`
- Triggers: HTTP API (ANY /{proxy+})

## Troubleshooting

### SAM Build Fails
```powershell
# Clear build artifacts
Remove-Item -Recurse -Force .aws-sam

# Rebuild
sam build --use-container
```

### Lambda Cold Start
Wait 5-10 seconds for environment variable changes to take effect after Lambda updates.

### Docker Build Context Issues
Ensure you're in the correct directory:
```powershell
# From deployment folder
cd MCPServer/deployment
docker build -f Dockerfile -t timezone-helper-mcp:latest ..

# Or from project root
cd Task02
docker build -f MCPServer/deployment/Dockerfile -t timezone-helper-mcp:latest MCPServer/
# Tag
docker tag mcpserver-lambda:latest <account-id>.dkr.ecr.us-east-1.amazonaws.com/mcpserver:latest

# Push
docker push <account-id>.dkr.ecr.us-east-1.amazonaws.com/mcpserver:latest

# Update Lambda function
aws lambda update-function-code `
  --function-name MCPServerFunction `
  --image-uri <account-id>.dkr.ecr.us-east-1.amazonaws.com/mcpserver:latest
```

## Monitoring

Prometheus metrics are available at `/metrics` endpoint when enabled.

Configure scraping in `prometheus.yml` and run:
```powershell
docker run -p 9090:9090 -v ${PWD}/prometheus.yml:/etc/prometheus/prometheus.yml prom/prometheus
```
