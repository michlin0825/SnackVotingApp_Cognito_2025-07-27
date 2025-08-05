# Infrastructure

This directory contains the AWS CDK infrastructure code for the Snack Voting App.

## Overview

The infrastructure is defined using AWS CDK with C#/.NET and creates:

- **S3 Bucket** - Static website hosting
- **Lambda Function** - .NET 8 ARM64 serverless compute
- **API Gateway** - RESTful API with CORS
- **DynamoDB Tables** - Snacks and UserVotes tables
- **Cognito User Pool** - Authentication with email verification
- **IAM Roles** - Least privilege permissions

## Deployment

```bash
# Install dependencies
dotnet restore

# Build the project
dotnet build

# Deploy to AWS
cdk deploy
```

## Configuration

The stack creates outputs that need to be used in the frontend configuration:

- `WebsiteURL` - S3 static website URL
- `ApiGatewayUrl` - API Gateway endpoint
- `UserPoolId` - Cognito User Pool ID
- `UserPoolClientId` - Cognito Client ID
- `WebsiteBucketName` - S3 bucket name

## Cost Optimization

- ARM64 Lambda architecture (20% cost savings)
- On-demand DynamoDB billing
- Regional API Gateway
- Reserved Lambda concurrency limits
