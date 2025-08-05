#!/bin/bash

# Deploy Snack Voting App to AWS
echo "🚀 Deploying Snack Voting App to AWS..."

cd "$(dirname "$0")/.."

# Step 1: Build Lambda function
echo "📦 Building Lambda function..."
./scripts/build-lambda.sh
if [ $? -ne 0 ]; then
    echo "❌ Lambda build failed"
    exit 1
fi

# Step 2: Deploy CDK infrastructure
echo "🏗️ Deploying CDK infrastructure..."
cd infrastructure
dotnet build src
if [ $? -ne 0 ]; then
    echo "❌ CDK build failed"
    exit 1
fi

# Bootstrap CDK if needed (only run once per account/region)
echo "🔧 Bootstrapping CDK..."
cdk bootstrap

# Deploy the stack
echo "🚀 Deploying stack..."
cdk deploy --require-approval never

if [ $? -eq 0 ]; then
    echo "✅ Infrastructure deployed successfully"
    
    # Get stack outputs
    echo "📋 Getting stack outputs..."
    OUTPUTS=$(cdk output --json)
    
    # Extract values
    API_URL=$(echo $OUTPUTS | jq -r '.ApiGatewayUrl // empty')
    USER_POOL_ID=$(echo $OUTPUTS | jq -r '.UserPoolId // empty')
    USER_POOL_CLIENT_ID=$(echo $OUTPUTS | jq -r '.UserPoolClientId // empty')
    WEBSITE_BUCKET=$(echo $OUTPUTS | jq -r '.WebsiteBucketName // empty')
    WEBSITE_URL=$(echo $OUTPUTS | jq -r '.WebsiteURL // empty')
    REGION=$(echo $OUTPUTS | jq -r '.Region // empty')
    
    echo "🔧 Updating frontend configuration..."
    cd ../frontend
    
    # Update app.js with actual values
    sed -i.bak "s|API_BASE_URL: '.*'|API_BASE_URL: '${API_URL}'|g" app.js
    sed -i.bak "s|USER_POOL_ID: '.*'|USER_POOL_ID: '${USER_POOL_ID}'|g" app.js
    sed -i.bak "s|USER_POOL_CLIENT_ID: '.*'|USER_POOL_CLIENT_ID: '${USER_POOL_CLIENT_ID}'|g" app.js
    sed -i.bak "s|REGION: '.*'|REGION: '${REGION}'|g" app.js
    sed -i.bak "s|S3_IMAGES_URL: '.*'|S3_IMAGES_URL: 'https://${WEBSITE_BUCKET}.s3.${REGION}.amazonaws.com'|g" app.js
    
    # Remove backup file
    rm app.js.bak
    
    echo "📤 Uploading frontend to S3..."
    aws s3 sync . s3://${WEBSITE_BUCKET} --delete
    
    if [ $? -eq 0 ]; then
        echo "✅ Deployment completed successfully!"
        echo ""
        echo "🌐 Website URL: ${WEBSITE_URL}"
        echo "🔗 API Gateway URL: ${API_URL}"
        echo "👤 User Pool ID: ${USER_POOL_ID}"
        echo "📱 Client ID: ${USER_POOL_CLIENT_ID}"
        echo ""
        echo "🎉 Your Snack Voting App is now live!"
    else
        echo "❌ Frontend upload failed"
        exit 1
    fi
else
    echo "❌ Infrastructure deployment failed"
    exit 1
fi
