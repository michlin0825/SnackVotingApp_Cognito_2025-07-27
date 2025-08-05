# 🚀 Deployment Guide

This guide will help you deploy the Snack Voting App to your own AWS account.

## 📋 Prerequisites

- **AWS CLI** configured with appropriate permissions
- **.NET 8 SDK** installed
- **AWS CDK CLI** installed (`npm install -g aws-cdk`)
- **Git** for cloning the repository

## 🔧 Step 1: Clone and Setup

```bash
# Clone the repository
git clone https://github.com/michlin0825/SnackVotingApp_Cognito_2025-07-27.git
cd SnackVotingApp_Cognito_2025-07-27

# Verify AWS CLI is configured
aws sts get-caller-identity
```

## 🏗️ Step 2: Deploy Infrastructure

```bash
# Navigate to infrastructure directory
cd infrastructure

# Install dependencies and build
dotnet restore
dotnet build

# Bootstrap CDK (first time only)
cdk bootstrap

# Deploy the stack
cdk deploy
```

**Note**: The deployment will take 15-20 minutes. Save the output values - you'll need them for frontend configuration.

## 📝 Step 3: Configure Frontend

After CDK deployment completes, you'll see output values like:

```
InfrastructureStack.ApiGatewayUrl = https://xxxxxxxxxx.execute-api.us-east-1.amazonaws.com/prod/
InfrastructureStack.UserPoolId = us-east-1_xxxxxxxxx
InfrastructureStack.UserPoolClientId = xxxxxxxxxxxxxxxxxxxxxxxxxx
InfrastructureStack.WebsiteBucketName = snack-voting-website-123456789012-us-east-1
InfrastructureStack.WebsiteURL = http://snack-voting-website-123456789012-us-east-1.s3-website-us-east-1.amazonaws.com
```

Create the frontend configuration:

```bash
# Navigate to frontend directory
cd ../frontend

# Copy the template and edit with your values
cp config.template.js config.js

# Edit config.js with your CDK output values
# Update:
# - API_BASE_URL with your ApiGatewayUrl
# - USER_POOL_ID with your UserPoolId  
# - USER_POOL_CLIENT_ID with your UserPoolClientId
# - REGION with your AWS region
# - S3_IMAGES_URL with your bucket URL
```

## 🔨 Step 4: Build and Deploy Lambda

```bash
# Navigate to Lambda source
cd ../src

# Build for ARM64 architecture
dotnet publish -c Release -r linux-arm64 --self-contained false -o lambda-package

# The Lambda function is automatically deployed via CDK
# If you make changes to Lambda code, redeploy with:
cd ../infrastructure
cdk deploy
```

## 🌐 Step 5: Deploy Frontend

```bash
# Navigate back to frontend directory
cd ../frontend

# Sync files to S3 bucket (use your bucket name from CDK outputs)
aws s3 sync . s3://YOUR-BUCKET-NAME --delete

# Example:
# aws s3 sync . s3://snack-voting-website-123456789012-us-east-1 --delete
```

## 🎯 Step 6: Initialize Database

The DynamoDB tables are created automatically, but you need to populate the snacks data:

```bash
# Use the provided script or manually add snacks via AWS Console
# The Lambda function will create initial snack data on first API call
```

## ✅ Step 7: Test Your Deployment

1. **Visit your website** using the WebsiteURL from CDK outputs
2. **Test public endpoint**: `curl https://your-api-gateway-url/api/snacks`
3. **Sign up** with a valid email address
4. **Verify email** with the code sent to your inbox
5. **Sign in** and test voting functionality

## 🔧 Configuration Files

### Frontend Configuration (`frontend/config.js`)
```javascript
const CONFIG = {
    API_BASE_URL: 'https://your-api-id.execute-api.your-region.amazonaws.com/prod',
    USER_POOL_ID: 'your-region_xxxxxxxxx',
    USER_POOL_CLIENT_ID: 'your-client-id',
    REGION: 'your-region',
    S3_IMAGES_URL: 'https://your-bucket-name.s3.your-region.amazonaws.com'
};
```

### Lambda Environment Variables (Set automatically by CDK)
- `SNACKS_TABLE_NAME`
- `USER_VOTES_TABLE_NAME` 
- `USER_POOL_ID`
- `USER_POOL_CLIENT_ID`
- `CORS_ORIGIN`

## 🔄 Making Changes

### Frontend Changes
```bash
cd frontend
# Make your changes to HTML, CSS, or JS files
aws s3 sync . s3://YOUR-BUCKET-NAME --delete
```

### Lambda Changes
```bash
cd src
# Make your changes to C# code
dotnet publish -c Release -r linux-arm64 --self-contained false -o lambda-package

cd ../infrastructure
cdk deploy
```

### Infrastructure Changes
```bash
cd infrastructure
# Make changes to InfrastructureStack.cs
cdk deploy
```

## 🧹 Cleanup

To avoid ongoing AWS charges, delete all resources:

```bash
cd infrastructure
cdk destroy

# Manually delete S3 bucket contents if needed
aws s3 rm s3://YOUR-BUCKET-NAME --recursive
```

## 🔍 Troubleshooting

### Common Issues

1. **CORS Errors**
   - Check API Gateway CORS configuration
   - Verify frontend config.js has correct API URL

2. **Authentication Failures**
   - Verify Cognito User Pool settings
   - Check User Pool ID and Client ID in config.js

3. **Lambda Errors**
   - Check CloudWatch logs: `/aws/lambda/InfrastructureStack-SnackVotingFunction`
   - Verify environment variables are set correctly

4. **CDK Deploy Fails**
   - Run `cdk bootstrap` if you haven't before
   - Check AWS CLI permissions
   - Verify .NET 8 SDK is installed

### Monitoring

- **CloudWatch Logs**: Monitor Lambda function execution
- **API Gateway Metrics**: Track request counts and errors
- **DynamoDB Metrics**: Monitor read/write capacity

## 💰 Cost Estimation

Expected monthly costs for low traffic (< 1000 users, < 10K requests):

- **Lambda**: ~$1.00
- **API Gateway**: ~$1.00  
- **DynamoDB**: ~$2.50
- **S3**: ~$0.50
- **Cognito**: ~$0.45

**Total**: ~$5.45/month

## 🎉 Success!

Once deployed, your serverless snack voting application will be live and ready for users to vote on their favorite snacks!

For support, please open an issue on the GitHub repository.
