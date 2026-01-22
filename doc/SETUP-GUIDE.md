# *REPOSITORY LINK :https://github.com/Anuji-weragoda/MCP-Server.git*

# TimeZone MCP Server - AWS Lambda Deployment Guide

## Table of Contents

- [Overview](#overview)
- [Quick Start](#quick-start)
- [Prerequisites](#prerequisites)
- [Project Structure](#project-structure)
- [AWS Lambda Deployment](#aws-lambda-deployment)
- [MCP Bridge Configuration](#mcp-bridge-configuration)
- [API Reference](#api-reference)
- [Testing](#testing)
- [Troubleshooting](#troubleshooting)
- [Security](#security)
- [Monitoring](#monitoring)
- [Useful AWS Commands](#useful-aws-commands)

---

## Overview

**TimeZone MCP Server** is a Model Context Protocol (MCP) server built with .NET 8 that provides:

- **Timezone Conversion**: Convert datetimes between timezones
- **Business Day Calculations**: Calculate working days and hours
- **Meeting Finder**: Find optimal meeting times across timezones
- **Holiday Management**: Dynamic holiday configuration
- **API Key Authentication**: Secure API access
- **MCP Protocol Support**: Native Model Context Protocol support
- **Serverless Ready**: Deploy to AWS Lambda

This guide covers **AWS Lambda deployment**.

---

## Quick Start

Deploy to AWS Lambda :

```bash
# Install AWS SAM CLI
# https://docs.aws.amazon.com/serverless-application-model/latest/developerguide/install-sam-cli.html

# Configure AWS credentials
aws configure
# Region: ap-south-1

# Deploy
cd MCPServer/deployment
sam build
sam deploy --guided

# Get endpoint from CloudFormation output
curl https://xxxxx.execute-api.ap-south-1.amazonaws.com/health
```

### MCP Bridge Integration

After Lambda deployment, configure the **MCP Bridge** (`aws-mcp-bridge-v2.js`) to connect Claude Desktop to your Lambda function:

```bash
# Install bridge dependencies
npm install

# Configure environment variables
$env:LAMBDA_API_URL = "https://xxxxx.execute-api.ap-south-1.amazonaws.com"
$env:API_KEY = "your-production-api-key"

# Test bridge connection
node aws-mcp-bridge-v2.js

# Configure Claude Desktop (see Bridge Configuration section below)
```

---

## Prerequisites

### System Requirements

| Component | Version | Purpose           |
| --------- | ------- | ----------------- |
| .NET SDK  | 8.0+    | Build application |
| AWS CLI   | 2.x+    | AWS management    |
| AWS SAM   | 1.x+    | Lambda deployment |
| Git       | Latest  | Clone repository  |

### AWS Requirements

- **AWS Account** with appropriate permissions
- **AWS Credentials** configured locally
- **IAM Role** with Lambda and CloudWatch permissions
- **Region**: ap-south-1 (or your preferred region)

### Install Prerequisites

```bash
# Install .NET 8
# https://dotnet.microsoft.com/download/dotnet/8.0
dotnet --version

# Install AWS CLI
# https://aws.amazon.com/cli/
aws --version

# Install AWS SAM CLI
# https://docs.aws.amazon.com/serverless-application-model/latest/developerguide/install-sam-cli.html
sam --version

# Configure AWS credentials
aws configure
# Enter: Access Key ID, Secret Access Key, Region (ap-south-1)

# Verify credentials
aws sts get-caller-identity
```

---

## Project Structure

```
Task02/
├── MCPServer/
│   ├── Program.cs                 # Application entry point
│   ├── Lambda.cs                  # Lambda entry point
│   ├── MCPServer.csproj           # Project file
│   ├── appsettings.json           # Production config
│   │
│   ├── Services/                  # Business logic
│   ├── MCP/                       # MCP implementation
│   ├── Models/                    # Data models
│   ├── Authentication/            # API key auth
│   │
│   └── deployment/                # Deployment config
│       ├── template.yaml          # SAM template ⭐
│       ├── samconfig.toml         # SAM config ⭐
│       ├── Dockerfile.lambda      # Lambda container
│       └── aws-lambda-tools-defaults.json
│
└── MCPServer.Tests/               # Tests

Key Files for AWS Deployment:
- template.yaml - CloudFormation template
- samconfig.toml - SAM configuration
```

## AWS Lambda Deployment

### Step 1: Prerequisites

```bash
# Verify .NET 8 installed
dotnet --version
# Should output: 8.x.x or higher

# Verify AWS SAM installed
sam --version
# Should output: SAM CLI version X.X.X

# Configure AWS credentials
aws configure

# Prompts:
# AWS Access Key ID: [Enter your access key]
# AWS Secret Access Key: [Enter your secret key]
# Default region name: ap-south-1
# Default output format: json

# Verify credentials
aws sts get-caller-identity
# Output should show your AWS account details
```

### Step 2: Clone Repository

```bash
# Clone to any location
git clone <repository-url>

# Navigate to the cloned folder
cd Task02
```

### Step 3: Review SAM Template (template.yaml)

File: `MCPServer/deployment/template.yaml`

```yaml
AWSTemplateFormatVersion: '2010-09-09'
Transform: AWS::Serverless-2016-10-31
Description: MCP Server Lambda Deployment

Globals:
  Function:
    Runtime: dotnet8           # .NET 8 runtime
    MemorySize: 512            # 512 MB memory
    Timeout: 30                # 30 seconds timeout
    Tags:
      Version: "1.0.1"

Parameters:
  ApiKeyEnv:
    Type: String
    Default: dev-api-key-12345
    Description: "API key for MCP Server (minimum 32 characters)"
    NoEcho: true
  
  HolidaysJson:
    Type: String
    Default: >
      {
        "UK":[{"start":"2026-12-25T05:00+13:00","end":"2026-12-28T18:00+13:00"}],
        "US":[{"start":"2026-12-25T12:30+13:00","end":"2026-12-29T00:00+13:00"}],
        "AU":[{"start":"2026-12-25T00:00+13:00","end":"2026-12-28T07:00+13:00"}],
        "NZ":[{"start":"2026-12-25T00:00+13:00","end":"2026-12-28T07:00+13:00"}]
      }
    Description: "Holiday periods by country code as JSON"

Resources:
  MCPServerFunction:
    Type: AWS::Serverless::Function
    Properties:
      Handler: MCPServer::MCPServer.LambdaEntryPoint::FunctionHandlerAsync
      CodeUri: ..
      Runtime: dotnet8
      Events:
        HttpApi:
          Type: HttpApi
          Properties:
            Path: /{proxy+}
            Method: ANY
      Environment:
        Variables:
          ASPNETCORE_ENVIRONMENT: Production
          ApiKeys__Keys__0: !Ref ApiKeyEnv
          HOLIDAYS: !Ref HolidaysJson

Outputs:
  ApiEndpoint:
    Description: "API Gateway endpoint URL"
    Value: !Sub "https://${ServerlessApi}.execute-api.${AWS::Region}.amazonaws.com"
  
  FunctionName:
    Description: "Lambda function name"
    Value: !Ref MCPServerFunction
  
  FunctionArn:
    Description: "Lambda function ARN"
    Value: !GetAtt MCPServerFunction.Arn

```

 **Key Parameters to Customize** :

* `ApiKeyEnv` – Your production API key (minimum 32 characters, marked as `NoEcho` for security).
* `HolidaysJson` – JSON defining holiday periods for supported regions. Adjust the `start` and `end` fields for your organization's calendar.
* `MemorySize` – Increase if your Lambda experiences timeouts.
* `Timeout` – Increase according to expected API processing time or slower external dependencies.

### Step 4: Review SAM Configuration (samconfig.toml)

File: `MCPServer/deployment/samconfig.toml`

```toml
version = 0.1

[default.deploy.parameters]
stack_name = "TimeZone-MCP-Server"        # CloudFormation stack name
resolve_s3 = true                          # Automatically upload local artifacts to S3
s3_prefix = "TimeZone-MCP-Server"          # S3 folder prefix for deployment artifacts
region = "ap-south-1"                      # AWS region for deployment
confirm_changeset = true                    # Prompt for confirmation before deploying changes
capabilities = "CAPABILITY_IAM"            # Required to create IAM resources
parameter_overrides = "ApiKeyEnv=\"dev-api-key-12345\""  # Override template parameters
image_repositories = []                     # Add ECR image repositories if needed

[default.global.parameters]
region = "ap-south-1"                      # Default region for SAM commands

capabilities = "CAPABILITY_IAM"
```

 **Notes for Customization** :

* `stack_name` – Change to your preferred CloudFormation stack name.
* `region` – Update if deploying to a different AWS region.
* `parameter_overrides` – Override template parameters such as `ApiKeyEnv` or `HolidaysJson`.
* `s3_prefix` – Folder in S3 where packaged Lambda code is stored.
* `image_repositories` – Use this if deploying container-based Lambdas.

### Step 5: Build Application

```bash
cd MCPServer/deployment

# Build for Lambda
sam build

# Output should show:
# Build Succeeded
# Built Artifacts  : .aws-sam/build
```

### Step 6: Deploy to Lambda (First Time)

```bash
cd MCPServer/deployment

# Deploy with guided setup (interactive)
sam deploy --guided

# Prompts you'll see:
# Stack Name [TimeZone-MCP-Server]: (press Enter or enter custom name)
# Region [ap-south-1]: (press Enter or select region)
# Parameter ApiKeyEnv [dev-api-key-12345]: enter-your-production-key
# Parameter HolidaysJson [...]: (press Enter or customize)
# Confirm changes before deploy [y/N]: y
# Allow SAM CLI IAM role creation [Y/n]: Y
# Save parameters to samconfig.toml [Y/n]: Y

# Deployment starts...
# CloudFormation stack creation complete
```

**First deployment takes 3-5 minutes.**

### Step 7: Get Deployment Details

After successful deployment, you'll see:

```
CloudFormation outputs from deployed stack:

Outputs                
-----------
Key                 Value                      
ApiEndpoint         https://f4y59tb0yd.execute-api.ap-south-1.amazonaws.com  
FunctionName        TimeZone-MCP-Server-MCPServerFunction-6PlJmV1xfKsz   
FunctionArn         arn:aws:lambda:ap-south-1:ACCOUNT:function:...
```

**Save these values** - you'll need them to test and update your Lambda function.

### Step 8: Verify Deployment

```bash
# Health check (no auth required)
curl https://f4y59tb0yd.execute-api.ap-south-1.amazonaws.com/health

# List timezones (requires API key)
curl -H "X-API-Key: your-api-key" \
  https://f4y59tb0yd.execute-api.ap-south-1.amazonaws.com/api/timezone/list

# Should return: 200 OK with timezone list
```

### Subsequent Deployments

After first deployment, updating is faster:

```bash
cd MCPServer/deployment

# Build
sam build

# Deploy (uses saved configuration)
sam deploy

# Or deploy with parameter overrides (no rebuild needed)
sam deploy --parameter-overrides \
  ApiKeyEnv="updated-api-key" \
  HolidaysJson='{"US":[...],"UK":[...]}'
```

```bash
# Real-time logs using SAM
sam logs --stack-name TimeZone-MCP-Server --tail

# Or using AWS CLI
FUNCTION_NAME="TimeZone-MCP-Server-MCPServerFunction-xxxxx"
aws logs tail /aws/lambda/$FUNCTION_NAME --follow

# Or view CloudWatch console
# https://console.aws.amazon.com/cloudwatch
```

## MCP Bridge Configuration

**File**: `aws-mcp-bridge-v2.js`

The MCP Bridge connects Claude Desktop to your deployed Lambda function over HTTP. It translates MCP protocol requests to Lambda API calls.

### How It Works

```
Claude Desktop 
    ↓ (MCP Protocol via stdio)
aws-mcp-bridge-v2.js (Node.js)
    ↓ (HTTP/REST)
Lambda Function (AWS)
    ↓
API Gateway
    ↓
Lambda Handler
```

### Setup Bridge

#### 1. Install Node.js Dependencies

```bash
# At root of project
npm install

# Verify axios is installed
npm list axios
```

**Required packages**: `axios` (HTTP client)

#### 2. Configure Environment Variables

Set your Lambda endpoint and API key:

```bash
# PowerShell
$env:LAMBDA_API_URL = "https://xxxxx.execute-api.ap-south-1.amazonaws.com"
$env:API_KEY = "your-production-api-key"

# Verify configuration
$env:LAMBDA_API_URL
$env:API_KEY

# Or save to .env file (not committed to git)
# LAMBDA_API_URL=https://xxxxx.execute-api.ap-south-1.amazonaws.com
# API_KEY=your-production-api-key
```

**Get LAMBDA_API_URL from SAM deployment output** (ApiEndpoint value).

#### 3. Test Bridge Connection

```bash
# Start bridge in test mode
node aws-mcp-bridge-v2.js

# You should see startup output:
# [STARTUP] MCP Bridge Configuration:
# [STARTUP] Lambda URL: https://xxxxx.execute-api.ap-south-1.amazonaws.com
# [STARTUP] API Key Set: Yes

# Ctrl+C to stop
```

### Configure Claude Desktop

1. **Locate Claude Desktop config file**:

   - Windows: `%APPDATA%\Claude\claude_desktop_config.json`
   - macOS: `~/Library/Application Support/Claude/claude_desktop_config.json`
2. **Add MCP Server Entry**:

```json
{
  "mcpServers": {
    "timezone-mcp": {
      "command": "node",
      "args": ["C:\\Users\\YourUsername\\Task02\\aws-mcp-bridge-v2.js"],
      "env": {
        "LAMBDA_API_URL": "https://xxxxx.execute-api.ap-south-1.amazonaws.com",
        "API_KEY": "your-production-api-key"
      }
    }
  }
}
```

**Replace these values with your actual settings**:

| Placeholder                                            | Replace With                     | Example                                                     |
| ------------------------------------------------------ | -------------------------------- | ----------------------------------------------------------- |
| `YourUsername`                                       | Your Windows username            | `C:\\Users\\AnujiWeragoda\\Task02\\aws-mcp-bridge-v2.js`  |
| Full path                                              | Your actual project path         | Replace entire path with your location                      |
| `https://xxxxx.execute-api.ap-south-1.amazonaws.com` | Your Lambda API Gateway endpoint | `https://f4y59tb0yd.execute-api.ap-south-1.amazonaws.com` |
| `your-production-api-key`                            | Your actual API key              | Your 32+ character production key                           |

3. **Restart Claude Desktop**:
   - Close Claude Desktop completely
   - Reopen Claude Desktop
   - Bridge should connect automatically

### Verify Bridge Connection

In Claude Desktop, ask:

```
"What timezone tools are available?"
```

Bridge should:

1. Send request to Lambda
2. Lambda returns available tools
3. Claude displays response

### Bridge Capabilities

The bridge exposes these MCP tools from Lambda:

- `convert_timezone` - Convert datetime between timezones
- `get_business_days` - Calculate business days
- `find_meeting_time` - Find optimal meeting times
- `get_timezone_info` - Get timezone details

## API Reference

### Authentication

All endpoints (except `/health`) require API key:

```bash
X-API-Key: your-api-key
```

### Endpoints

#### 1. Health Check (No Auth)

```http
GET /health

Response: 200 OK
{
  "status": "Healthy"
}
```

#### 2. List Timezones

```http
GET /api/timezone/list?search=Pacific

Headers:
  X-API-Key: your-api-key

Response: 200 OK
{
  "timezones": [
    {
      "id": "Pacific Standard Time",
      "displayName": "(UTC-08:00) Pacific Time (US & Canada)"
    }
  ]
}
```

#### 3. Get Timezone Info

```http
GET /api/timezone/info?timezoneId=Pacific%20Standard%20Time

Headers:
  X-API-Key: your-api-key

Response: 200 OK
{
  "id": "Pacific Standard Time",
  "baseUtcOffset": "-08:00",
  "supportsDateLightSavingTime": true
}
```

#### 4. Convert Timezone

```http
POST /api/timezone/convert

Headers:
  X-API-Key: your-api-key
  Content-Type: application/json

Body:
{
  "sourceTimezone": "Pacific Standard Time",
  "targetTimezone": "Eastern Standard Time",
  "dateTime": "2026-01-15T10:00:00"
}

Response: 200 OK
{
  "sourceDateTime": "2026-01-15T10:00:00",
  "targetDateTime": "2026-01-15T13:00:00",
  "utcDateTime": "2026-01-15T18:00:00Z"
}
```

#### 5. Calculate Business Days

```http
POST /api/business/calculate-days

Headers:
  X-API-Key: your-api-key
  Content-Type: application/json

Body:
{
  "startDate": "2026-01-01",
  "endDate": "2026-01-31",
  "timezone": "Eastern Standard Time",
  "countryCode": "US"
}

Response: 200 OK
{
  "totalDays": 31,
  "businessDays": 21,
  "weekendDays": 8,
  "holidayDays": 1
}
```

#### 6. MCP Tool Discovery

```http
POST /mcp/tools

Headers:
  X-API-Key: your-api-key

Response: 200 OK
{
  "tools": [
    {
      "name": "convert_timezone",
      "description": "Convert a datetime from one timezone to another"
    }
  ]
}
```

#### 7. MCP Execute Tool

```http
POST /mcp/execute

Headers:
  X-API-Key: your-api-key

Body:
{
  "tool": "convert_timezone",
  "parameters": {
    "sourceTimezone": "Pacific Standard Time",
    "targetTimezone": "Eastern Standard Time",
    "dateTime": "2026-01-15T10:00:00"
  }
}

Response: 200 OK
{
  "success": true,
  "result": {...}
}
```

---

## Testing

### Using cURL

```bash
# Test health (replace URL with your endpoint)
curl https://f4y59tb0yd.execute-api.ap-south-1.amazonaws.com/health

# List timezones
curl -H "X-API-Key: your-api-key" \
  https://f4y59tb0yd.execute-api.ap-south-1.amazonaws.com/api/timezone/list

# Convert timezone
curl -X POST \
  https://f4y59tb0yd.execute-api.ap-south-1.amazonaws.com/api/timezone/convert \
  -H "X-API-Key: your-api-key" \
  -H "Content-Type: application/json" \
  -d '{
    "sourceTimezone": "Pacific Standard Time",
    "targetTimezone": "Eastern Standard Time",
    "dateTime": "2026-01-15T10:00:00"
  }'
```

### Using Postman

1. Import collection: `MCPServer/tests/MCPServer-Postman-Collection.json`
2. Set base URL: Your API Gateway endpoint
3. Set API key: `X-API-Key` header
4. Run requests

### Using REST Client (VS Code)

1. Open `MCPServer/tests/MCPServer.http`
2. Update URL to your endpoint
3. Update API key
4. Click "Send Request"

### Run Unit Tests Locally

```bash
cd MCPServer.Tests

# Run all tests
dotnet test

# Run specific test
dotnet test --filter ClassName=TimezoneServiceTests

# With coverage
dotnet test /p:CollectCoverage=true /p:CoverageFormat=cobertura
```

---

### AWS IAM Permissions

Minimum required policy:

```json
{
  "Version": "2012-10-17",
  "Statement": [
    {
      "Effect": "Allow",
      "Action": [
        "logs:CreateLogGroup",
        "logs:CreateLogStream",
        "logs:PutLogEvents"
      ],
      "Resource": "arn:aws:logs:*:*:*"
    },
    {
      "Effect": "Allow",
      "Action": [
        "lambda:InvokeFunction"
      ],
      "Resource": "arn:aws:lambda:*:*:function:TimeZone-MCP-Server*"
    }
  ]
}
```

---

## Monitoring

### CloudWatch Metrics

View in AWS Console:

- https://console.aws.amazon.com/cloudwatch

**Key Metrics**:

- **Invocations** - Number of function calls
- **Duration** - Execution time (ms)
- **Errors** - Number of failed invocations
- **Throttles** - Rate limit hits
- **ConcurrentExecutions** - Parallel executions

### SAM Commands

```bash
sam init                               # Create new SAM project
sam build                              # Build application
sam build --use-container              # Build with Docker
sam deploy --guided                    # Deploy (interactive)
sam deploy                             # Deploy (non-interactive)
sam logs --stack-name NAME --tail      # View logs
sam delete                             # Delete stack
sam validate                           # Validate template
```

---

## Configuration Reference

### template.yaml Parameters

| Parameter    | Default           | Purpose                | Example                 |
| ------------ | ----------------- | ---------------------- | ----------------------- |
| ApiKeyEnv    | dev-api-key-12345 | API authentication key | your-production-key     |
| HolidaysJson | US holidays       | Holiday configuration  | {"US":[...],"UK":[...]} |

### Lambda Environment Variables

| Variable               | Purpose               | Example      |
| ---------------------- | --------------------- | ------------ |
| ASPNETCORE_ENVIRONMENT | Runtime environment   | Production   |
| ApiKeys__Keys__0       | API key for auth      | your-api-key |
| HOLIDAYS               | Holiday configuration | [{...}]      |

**Last Updated**: January , 2026
