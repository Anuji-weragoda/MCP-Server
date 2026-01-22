# AWS Credentials Setup Script
# Prompts you once for credentials and stores them permanently

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "AWS Credentials Setup for Holiday Tools" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Prompt for credentials
Write-Host "Enter your AWS credentials (from AWS Console):" -ForegroundColor Yellow
Write-Host ""

$accessKeyId = Read-Host "AWS Access Key ID (starts with AKIA)"
$secretAccessKey = Read-Host "AWS Secret Access Key" -AsSecureString
$secretAccessKeyPlain = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto([System.Runtime.InteropServices.Marshal]::SecureStringToCoTaskMemUnicode($secretAccessKey))

Write-Host ""
Write-Host "Configuring AWS CLI..." -ForegroundColor Green

# Create .aws directory if it doesn't exist
$awsDir = "$env:USERPROFILE\.aws"
if (-not (Test-Path $awsDir)) {
    New-Item -ItemType Directory -Path $awsDir -Force | Out-Null
    Write-Host "Created .aws directory" -ForegroundColor Green
}

# Create credentials file
$credentialsFile = "$awsDir\credentials"
$credentialsContent = @"
[default]
aws_access_key_id = $accessKeyId
aws_secret_access_key = $secretAccessKeyPlain
"@

Set-Content -Path $credentialsFile -Value $credentialsContent -Force
Write-Host "Saved credentials to: $credentialsFile" -ForegroundColor Green

# Create config file
$configFile = "$awsDir\config"
$configContent = @"
[default]
region = ap-south-1
output = json
"@

Set-Content -Path $configFile -Value $configContent -Force
Write-Host "Saved config to: $configFile" -ForegroundColor Green

Write-Host ""
Write-Host "Verifying credentials..." -ForegroundColor Yellow
Write-Host ""

# Test credentials
$testResult = aws sts get-caller-identity 2>&1

if ($LASTEXITCODE -eq 0) {
    Write-Host "SUCCESS! AWS credentials are configured correctly." -ForegroundColor Green
    Write-Host ""
    Write-Host $testResult
    Write-Host ""
    Write-Host "Your AWS account is verified and ready to use!" -ForegroundColor Green
} else {
    Write-Host "ERROR: Credentials verification failed." -ForegroundColor Red
    Write-Host ""
    Write-Host $testResult
    Write-Host ""
    Write-Host "Please check your Access Key ID and Secret Access Key." -ForegroundColor Yellow
    exit 1
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Next Steps:" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "1. Restart Claude Desktop completely:" -ForegroundColor Yellow
Write-Host "   - Close Claude Desktop"
Write-Host "   - Wait 5 seconds"
Write-Host "   - Reopen Claude Desktop"
Write-Host ""
Write-Host "2. Test the holiday tools:" -ForegroundColor Yellow
Write-Host "   - Say: 'Add holiday for UK: start 2026-02-14, end 2026-02-16'"
Write-Host "   - Or: 'View holidays'"
Write-Host ""
Write-Host "Holiday tools should now work!" -ForegroundColor Green
Write-Host ""
