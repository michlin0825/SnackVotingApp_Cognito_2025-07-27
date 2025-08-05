#!/bin/bash

# 🚀 Snack Voting App - Complete Deployment Script
# This script automates the entire deployment process
# User only needs to specify AWS region

set -e  # Exit on any error

echo "🍿 Snack Voting App - Complete Deployment"
echo "========================================"
echo ""

# Check prerequisites
echo "🔍 Checking prerequisites..."

# Check AWS CLI
if ! command -v aws &> /dev/null; then
    echo "❌ AWS CLI not found. Please install AWS CLI first."
    exit 1
fi

# Check .NET 8
if ! command -v dotnet &> /dev/null; then
    echo "❌ .NET SDK not found. Please install .NET 8 SDK first."
    exit 1
fi

# Check CDK
if ! command -v cdk &> /dev/null; then
    echo "❌ AWS CDK not found. Installing CDK..."
    npm install -g aws-cdk
fi

echo "✅ Prerequisites check complete"
echo ""

# Prompt for region (ONLY USER INPUT REQUIRED)
echo "📍 AWS Region Configuration"
echo "Available regions: us-east-1, us-west-2, eu-west-1, ap-southeast-1, etc."
read -p "Enter your preferred AWS region: " AWS_REGION

if [ -z "$AWS_REGION" ]; then
    echo "❌ AWS region is required"
    exit 1
fi

export AWS_DEFAULT_REGION=$AWS_REGION
echo "✅ Using region: $AWS_REGION"
echo ""

# Verify AWS credentials
echo "🔐 Verifying AWS credentials..."
ACCOUNT_ID=$(aws sts get-caller-identity --query Account --output text 2>/dev/null || echo "")
if [ -z "$ACCOUNT_ID" ]; then
    echo "❌ AWS credentials not configured. Please run 'aws configure' first."
    exit 1
fi

echo "✅ AWS Account: $ACCOUNT_ID"
echo "✅ AWS Region: $AWS_REGION"
echo ""

# Deploy infrastructure
echo "🏗️ Deploying AWS infrastructure..."
echo "This will take 15-20 minutes..."
cd infrastructure

echo "📦 Installing .NET dependencies..."
dotnet restore > /dev/null
echo "📦 Installing AWS Solutions Constructs..."
dotnet add package AWS.Solutions.Constructs.CognitoToApiGatewayToLambda --version 2.70.0 > /dev/null 2>&1 || echo "   (Solutions Constructs already installed)"
dotnet add package AWS.Solutions.Constructs.LambdaToDynamoDB --version 2.70.0 > /dev/null 2>&1 || echo "   (Solutions Constructs already installed)"
dotnet build > /dev/null

echo "🚀 Bootstrapping CDK (if needed)..."
cdk bootstrap --require-approval never

echo "☁️ Deploying CDK stack..."
cdk deploy --require-approval never

if [ $? -ne 0 ]; then
    echo "❌ CDK deployment failed"
    exit 1
fi

echo "✅ Infrastructure deployed successfully"
echo ""

# Extract configuration from CloudFormation outputs
echo "📝 Extracting configuration values..."

API_URL=$(aws cloudformation describe-stacks \
    --stack-name InfrastructureStack \
    --query 'Stacks[0].Outputs[?OutputKey==`ApiGatewayUrl`].OutputValue' \
    --output text)

USER_POOL_ID=$(aws cloudformation describe-stacks \
    --stack-name InfrastructureStack \
    --query 'Stacks[0].Outputs[?OutputKey==`UserPoolId`].OutputValue' \
    --output text)

CLIENT_ID=$(aws cloudformation describe-stacks \
    --stack-name InfrastructureStack \
    --query 'Stacks[0].Outputs[?OutputKey==`UserPoolClientId`].OutputValue' \
    --output text)

BUCKET_NAME=$(aws cloudformation describe-stacks \
    --stack-name InfrastructureStack \
    --query 'Stacks[0].Outputs[?OutputKey==`WebsiteBucketName`].OutputValue' \
    --output text)

WEBSITE_URL=$(aws cloudformation describe-stacks \
    --stack-name InfrastructureStack \
    --query 'Stacks[0].Outputs[?OutputKey==`WebsiteURL`].OutputValue' \
    --output text)

echo "✅ Configuration extracted:"
echo "   API Gateway: $API_URL"
echo "   User Pool ID: $USER_POOL_ID"
echo "   Client ID: $CLIENT_ID"
echo "   S3 Bucket: $BUCKET_NAME"
echo ""

# Create frontend configuration
echo "⚙️ Configuring frontend..."
cd ../frontend

cat > config.js << EOF
// Auto-generated configuration from deployment
// Generated on: $(date)
// AWS Region: $AWS_REGION
// AWS Account: $ACCOUNT_ID

const CONFIG = {
    API_BASE_URL: '$API_URL',
    USER_POOL_ID: '$USER_POOL_ID',
    USER_POOL_CLIENT_ID: '$CLIENT_ID',
    REGION: '$AWS_REGION',
    S3_IMAGES_URL: 'https://$BUCKET_NAME.s3.$AWS_REGION.amazonaws.com'
};

// Export for use in app.js
if (typeof module !== 'undefined' && module.exports) {
    module.exports = CONFIG;
}
EOF

echo "✅ Frontend configuration created"
echo ""

# Build Lambda function
echo "🔨 Building Lambda function..."
cd ../src
dotnet publish -c Release -r linux-arm64 --self-contained false -o lambda-package > /dev/null

if [ $? -ne 0 ]; then
    echo "❌ Lambda build failed"
    exit 1
fi

echo "✅ Lambda function built"
echo ""

# Deploy frontend to S3
echo "🌐 Deploying frontend to S3..."
cd ../frontend
aws s3 sync . s3://$BUCKET_NAME --delete --exclude "config.template.js"

if [ $? -ne 0 ]; then
    echo "❌ Frontend deployment failed"
    exit 1
fi

echo "✅ Frontend deployed to S3"
echo ""

# Initialize database with sample data (optional)
echo "🗄️ Initializing database..."
echo "Database will be initialized on first API call"
echo ""

# Final success message
echo "🎉 DEPLOYMENT COMPLETE!"
echo "======================"
echo ""
echo "📊 Deployment Summary:"
echo "   AWS Account: $ACCOUNT_ID"
echo "   AWS Region: $AWS_REGION"
echo "   S3 Bucket: $BUCKET_NAME"
echo "   API Gateway: $API_URL"
echo ""
echo "🌐 Your application is live at:"
echo "   $WEBSITE_URL"
echo ""
echo "🎮 Next Steps:"
echo "   1. Visit the website URL above"
echo "   2. Sign up with your email address"
echo "   3. Verify your email with the code sent"
echo "   4. Sign in and start voting!"
echo ""
echo "📚 Monitoring:"
echo "   - CloudWatch Logs: /aws/lambda/InfrastructureStack-SnackVotingFunction"
echo "   - API Gateway Logs: Available in CloudWatch"
echo "   - DynamoDB Tables: SnackVoting-Snacks, SnackVoting-UserVotes"
echo ""
echo "🧹 To clean up resources later:"
echo "   cd infrastructure && cdk destroy"
echo ""
echo "✨ Happy voting! 🍿"
