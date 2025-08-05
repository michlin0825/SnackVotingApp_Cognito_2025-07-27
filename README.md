# 🍿 Popular Snacks Poll - Serverless AWS Edition

A serverless web application for polling on popular snacks, built with AWS Lambda, DynamoDB, Cognito authentication, and deployed via AWS CDK. Transformed from ASP.NET Core to a cost-optimized serverless architecture while preserving all original functionality.

![Snack Voting App Screenshot](screenshot/app.png)

## 🚀 Architecture Overview

```
Frontend (S3) ↔ API Gateway ↔ Lambda (.NET 8) ↔ DynamoDB
                     ↕
              Cognito User Pool
```

**Serverless Stack:**
- ✅ **S3 Static Website Hosting** - Frontend delivery
- ✅ **AWS Lambda** - .NET 8 ARM64 serverless compute
- ✅ **API Gateway** - RESTful API with Cognito authorization
- ✅ **DynamoDB** - NoSQL database with on-demand billing
- ✅ **Cognito User Pool** - Email-based authentication
- ✅ **CDK Infrastructure** - Infrastructure as Code with C#/.NET

## 🎮 How to Use

1. **Deploy the infrastructure** using AWS CDK
2. **Sign up** with your email address (verification required)
3. **Sign in** to unlock voting functionality
4. **Select** any snack (highlights in blue)
5. **Click VOTE** to submit (one vote per snack per user)
6. **View results** updated in real-time
7. **Sign out** when finished

## 🔐 Authentication Features

- **Email-based registration** with verification codes
- **JWT token authentication** for secure API access
- **Duplicate vote prevention** per user per snack
- **Session persistence** across browser sessions
- **Anonymous result viewing** (no auth required)
- **Protected voting** (authentication required)

## 🏗️ Technical Architecture

### **Frontend (S3 + CloudFront)**
- **Static hosting** on S3 with public read access
- **Vanilla JavaScript** with Cognito SDK integration
- **Responsive design** with mobile-first approach
- **Authentication UI** with sign-up/sign-in modals
- **Real-time updates** after voting actions

### **Backend (Lambda + API Gateway)**
- **Single Lambda function** with routing pattern
- **.NET 8 runtime** on ARM64 architecture (20% cost savings)
- **Regional API Gateway** for cost optimization
- **Cognito authorizer** for protected endpoints
- **CORS enabled** for cross-origin requests

### **Database (DynamoDB)**
- **Snacks table** - Stores snack data with vote counts
- **UserVotes table** - Prevents duplicate voting
- **On-demand billing** for cost optimization
- **Atomic operations** for vote counting
- **Auto-scaling** based on demand

### **Infrastructure (CDK)**
- **AWS Solutions Constructs (L3)** - High-level patterns with built-in best practices
- **Cognito + API Gateway + Lambda** - Integrated authentication and API pattern
- **Lambda + DynamoDB** - Serverless data access pattern
- **Automatic IAM permissions** - Least privilege security
- **Cost-optimized configuration** - ARM64 Lambda, on-demand DynamoDB

### **Authentication (Cognito)**
- **User Pool** with email sign-in
- **JWT token validation** with JWKS
- **Email verification** required for new accounts
- **Password policy** configured for security
- **Client integration** without secrets (public client)

## 📁 Project Structure

```
SnackVotingApp_Cognito_2025-07-27/
├── infrastructure/                    # CDK Infrastructure Code
│   └── src/Infrastructure/
│       ├── InfrastructureStack.cs    # Main CDK stack definition
│       ├── Program.cs                # CDK app entry point
│       └── Infrastructure.csproj     # CDK project file
├── src/                              # Lambda Function Code
│   ├── Functions/
│   │   └── SnackHandler.cs          # Main Lambda handler
│   ├── Services/
│   │   ├── DynamoDbService.cs       # Database operations
│   │   └── AuthService.cs           # JWT token validation
│   ├── Models/
│   │   └── Snack.cs                 # Data models
│   └── SnackVoting.csproj           # Lambda project file
├── frontend/                         # Static Website Files
│   ├── index.html                   # Main page with auth UI
│   ├── app.js                       # Frontend logic + Cognito SDK
│   ├── styles.css                   # Responsive styling
│   └── *.jpg                        # Nova Canvas generated images
└── README.md                        # This file
```

## 🍪 Available Snacks

| Snack | Description | Image Source | Initial Votes |
|-------|-------------|--------------|---------------|
| 🍪 Cookies | Chocolate chip cookies | Nova Canvas | 0 |
| 🍿 Popcorn | Movie theater snack | Nova Canvas | 0 |
| 🥔 Potato Chips | Crispy comfort snack | Nova Canvas | 0 |
| 🥨 Pretzels | Twisted salted snack | Nova Canvas | 0 |
| 🌮 Tortilla Chips | Perfect for dipping | Nova Canvas | 0 |

*All images custom-generated using Amazon Bedrock Nova Canvas*

## 🔧 API Endpoints

### **Public Endpoints**
- `GET /api/snacks` - Retrieve all snacks with vote counts

### **Protected Endpoints** (Require Cognito JWT)
- `POST /api/snacks/{id}/vote` - Vote for a specific snack

### **Authentication Flow**
1. User signs up/signs in via Cognito
2. Frontend receives JWT token
3. Token included in Authorization header
4. Lambda validates token against Cognito JWKS
5. User ID extracted for vote tracking

## 💰 Cost Optimization Features

- **ARM64 Lambda** - 20% cost reduction vs x86_64
- **On-demand DynamoDB** - Pay only for actual usage
- **Regional API Gateway** - Lower cost than edge-optimized
- **S3 static hosting** - Minimal hosting costs
- **Single Lambda function** - Reduced cold start overhead
- **Reserved concurrency limit** - Prevents cost spikes

**Estimated Monthly Cost**: ~$5.45 for low traffic scenarios

## 🚀 Deployment

### **Quick Start (Recommended)**
```bash
# Clone the repository
git clone https://github.com/michlin0825/SnackVotingApp_Cognito_2025-07-27.git
cd SnackVotingApp_Cognito_2025-07-27

# Run automated deployment (only requires AWS region input)
./deploy-complete.sh
```

### **Manual Deployment**
See [DEPLOYMENT_COMPLETE.md](DEPLOYMENT_COMPLETE.md) for detailed step-by-step instructions.

### **Prerequisites**
- AWS CLI configured with appropriate permissions
- .NET 8 SDK installed
- AWS CDK CLI installed (`npm install -g aws-cdk`)

### **User Input Required**
- **AWS Region** (e.g., `us-east-1`, `us-west-2`, `eu-west-1`)

**Everything else is automatically generated:**
- AWS Account ID (detected from CLI)
- API Gateway URLs (generated by CDK)
- Cognito User Pool IDs (generated by CDK)
- S3 Bucket names (auto-generated)
- All configuration values (extracted from deployment)

## 🔍 Monitoring & Troubleshooting

### **CloudWatch Logs**
- Lambda function logs: `/aws/lambda/InfrastructureStack-SnackVotingFunction`
- API Gateway logs: Enabled for error tracking

### **DynamoDB Metrics**
- Read/write capacity utilization
- Throttling events
- Item counts

### **Common Issues**
- **CORS errors**: Check API Gateway CORS configuration
- **Authentication failures**: Verify Cognito User Pool settings
- **Vote not counting**: Check DynamoDB permissions and duplicate vote logic

## 🧪 Testing

### **Frontend Testing**
```bash
# Open browser developer tools and test:
# 1. Sign up with valid email
# 2. Verify email with code
# 3. Sign in and vote
# 4. Check vote count updates
# 5. Try voting again (should be prevented)
```

### **API Testing**
```bash
# Test public endpoint
curl https://your-api-gateway-url/api/snacks

# Test protected endpoint (requires valid JWT)
curl -X POST https://your-api-gateway-url/api/snacks/1/vote \
  -H "Authorization: Bearer YOUR_JWT_TOKEN"
```

## 📈 Performance Characteristics

- **Cold start**: ~2-3 seconds (ARM64 .NET 8)
- **Warm requests**: ~100-200ms
- **Database queries**: ~50-100ms (DynamoDB)
- **Authentication**: ~200-300ms (JWT validation)
- **Concurrent users**: Scales automatically
- **Vote consistency**: Atomic DynamoDB operations

## 🎯 Key Achievements

- ✅ **100% functionality preserved** from original ASP.NET Core app
- ✅ **Serverless transformation** with cost optimization
- ✅ **Authentication layer** added with Cognito integration
- ✅ **Duplicate vote prevention** implemented
- ✅ **Real-time UI updates** maintained
- ✅ **Mobile responsive design** preserved
- ✅ **Professional Nova Canvas images** retained
- ✅ **Infrastructure as Code** with CDK
- ✅ **Security best practices** implemented

## 🔧 Configuration

### **Environment Variables** (Lambda)
- `SNACKS_TABLE_NAME` - DynamoDB snacks table name
- `USER_VOTES_TABLE_NAME` - DynamoDB user votes table name
- `USER_POOL_ID` - Cognito User Pool ID
- `USER_POOL_CLIENT_ID` - Cognito User Pool Client ID
- `AWS_REGION` - AWS region for services

### **Frontend Configuration** (Embedded in app.js)
⚠️ **IMPORTANT**: The `frontend/app.js` file contains placeholder values. You must:
1. Copy `frontend/config.template.js` to `frontend/config.js`
2. Update with your actual CDK deployment outputs
3. Never commit the actual `config.js` file with real values

Required configuration:
- Cognito User Pool ID and Client ID
- API Gateway endpoint URL
- AWS region configuration

## 🔄 Development Workflow

1. **Make changes** to Lambda code in `src/`
2. **Build Lambda** with `dotnet publish`
3. **Deploy infrastructure** with `cdk deploy`
4. **Update frontend** files in `frontend/`
5. **Sync to S3** with `aws s3 sync`
6. **Test functionality** in browser

## 🛡️ Security Features

- **JWT token validation** with Cognito JWKS
- **HTTPS enforcement** via S3/CloudFront
- **CORS properly configured** for security
- **Input validation** on all API endpoints
- **Rate limiting** via API Gateway throttling
- **IAM least privilege** for all services
- **No hardcoded secrets** in code

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/amazing-feature`)
3. Commit your changes (`git commit -m 'Add some amazing feature'`)
4. Push to the branch (`git push origin feature/amazing-feature`)
5. Open a Pull Request

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## 🙏 Acknowledgments

- **Amazon Bedrock Nova Canvas** for generating professional snack images
- **AWS CDK** for Infrastructure as Code capabilities
- **AWS Cognito** for seamless authentication
- **AWS Lambda** for serverless compute efficiency

---

**Ready to vote! 🗳️** Deploy this application and cast your vote for your favorite snack!
