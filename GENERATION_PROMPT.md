# 🚀 Complete Serverless Snack Voting Application Generation Prompt

**Objective**: Generate a complete serverless AWS snack voting application with Cognito authentication, built using AWS CDK (C#/.NET), Lambda (.NET 8), DynamoDB, and S3 static hosting. This application allows users to vote for their favorite snacks with real-time results and secure authentication.

**Live Reference**: http://snack-voting-website-111735445051-us-east-1.s3-website-us-east-1.amazonaws.com

## 📋 Application Overview

**Core Functionality:**
- **5 Snacks Available**: Cookies, Popcorn, Potato Chips, Pretzels, Tortilla Chips
- **Authentication Required**: Users must sign up/sign in to vote
- **Anonymous Viewing**: Anyone can view results without authentication
- **Duplicate Prevention**: One vote per user per snack
- **Real-time Updates**: Vote counts update immediately after voting
- **Responsive Design**: Mobile-first design with professional styling

**Architecture Pattern:**
- **Serverless**: AWS Lambda, DynamoDB, S3, API Gateway, Cognito
- **Cost-Optimized**: ARM64 Lambda, on-demand DynamoDB, regional API Gateway
- **Infrastructure as Code**: AWS CDK with C#/.NET
- **Security**: JWT token validation, CORS, IAM least privilege

## 🏗️ Infrastructure Requirements (AWS CDK C#/.NET)

### **CDK Project Structure**
```
infrastructure/
├── src/Infrastructure/
│   ├── InfrastructureStack.cs     # Main CDK stack
│   ├── Program.cs                 # CDK app entry point
│   ├── Infrastructure.csproj      # CDK project file
│   └── GlobalSuppressions.cs     # Code analysis suppressions
├── cdk.json                       # CDK configuration
└── README.md                      # CDK documentation
```

### **CDK Stack Components (InfrastructureStack.cs)**

**1. S3 Bucket for Static Website Hosting:**
```csharp
var websiteBucket = new Bucket(this, "SnackVotingWebsiteBucket", new BucketProps
{
    BucketName = $"snack-voting-website-{Account}-{Region}",
    WebsiteIndexDocument = "index.html",
    WebsiteErrorDocument = "index.html",
    PublicReadAccess = true,
    BlockPublicAccess = new BlockPublicAccess(new BlockPublicAccessOptions
    {
        BlockPublicAcls = false,
        BlockPublicPolicy = false,
        IgnorePublicAcls = false,
        RestrictPublicBuckets = false
    }),
    Cors = new ICorsRule[]
    {
        new CorsRule
        {
            AllowedMethods = new HttpMethods[] { HttpMethods.GET },
            AllowedOrigins = new string[] { "*" },
            AllowedHeaders = new string[] { "*" }
        }
    },
    RemovalPolicy = RemovalPolicy.DESTROY
});
```

**2. DynamoDB Tables:**
```csharp
// Snacks table
var snacksTable = new Table(this, "SnacksTable", new TableProps
{
    TableName = "SnackVoting-Snacks",
    BillingMode = BillingMode.PAY_PER_REQUEST,
    PartitionKey = new Attribute { Name = "id", Type = AttributeType.NUMBER },
    RemovalPolicy = RemovalPolicy.DESTROY
});

// User votes table for duplicate prevention
var userVotesTable = new Table(this, "UserVotesTable", new TableProps
{
    TableName = "SnackVoting-UserVotes",
    BillingMode = BillingMode.PAY_PER_REQUEST,
    PartitionKey = new Attribute { Name = "userId", Type = AttributeType.STRING },
    SortKey = new Attribute { Name = "snackId", Type = AttributeType.NUMBER },
    RemovalPolicy = RemovalPolicy.DESTROY
});
```

**3. Cognito User Pool:**
```csharp
var userPool = new UserPool(this, "SnackVotingUserPool", new UserPoolProps
{
    UserPoolName = "SnackVotingUsers",
    SignInAliases = new SignInAliases { Email = true },
    SelfSignUpEnabled = true,
    Mfa = Mfa.OFF,
    PasswordPolicy = new PasswordPolicy
    {
        MinLength = 8,
        RequireLowercase = false,
        RequireUppercase = false,
        RequireDigits = false,
        RequireSymbols = false
    },
    UserVerification = new UserVerificationConfig
    {
        EmailSubject = "Verify your email for Snack Voting!",
        EmailBody = "Hello {username}, Your verification code is {####}",
        EmailStyle = VerificationEmailStyle.CODE
    },
    AutoVerify = new AutoVerifiedAttrs { Email = true }
});

var userPoolClient = new UserPoolClient(this, "SnackVotingUserPoolClient", new UserPoolClientProps
{
    UserPool = userPool,
    GenerateSecret = false,
    AuthFlows = new AuthFlow { UserSrp = true, UserPassword = true }
});
```

**4. Lambda Function (.NET 8 ARM64):**
```csharp
var snackFunction = new Function(this, "SnackVotingFunction", new FunctionProps
{
    Runtime = Runtime.DOTNET_8,
    Architecture = Architecture.ARM_64,
    Handler = "SnackVoting::SnackVoting.Functions.SnackHandler::Handler",
    Code = Code.FromAsset("../src/lambda-package"),
    MemorySize = 512,
    Timeout = Duration.Seconds(10),
    Role = lambdaRole,
    Environment = new Dictionary<string, string>
    {
        ["SNACKS_TABLE_NAME"] = snacksTable.TableName,
        ["USER_VOTES_TABLE_NAME"] = userVotesTable.TableName,
        ["USER_POOL_ID"] = userPool.UserPoolId,
        ["USER_POOL_CLIENT_ID"] = userPoolClient.UserPoolClientId,
        ["CORS_ORIGIN"] = websiteBucket.BucketWebsiteUrl
    },
    ReservedConcurrentExecutions = 5
});
```

**5. API Gateway with Cognito Authorizer:**
```csharp
var api = new RestApi(this, "SnackVotingApi", new RestApiProps
{
    RestApiName = "SnackVotingAPI",
    Description = "API for Snack Voting Application",
    EndpointConfiguration = new EndpointConfiguration
    {
        Types = new EndpointType[] { EndpointType.REGIONAL }
    },
    DefaultCorsPreflightOptions = new CorsOptions
    {
        AllowOrigins = new string[] { "*" },
        AllowMethods = new string[] { "GET", "POST", "OPTIONS" },
        AllowHeaders = new string[] { "Content-Type", "Authorization" }
    }
});

var cognitoAuthorizer = new CognitoUserPoolsAuthorizer(this, "SnackVotingAuthorizer", new CognitoUserPoolsAuthorizerProps
{
    CognitoUserPools = new IUserPool[] { userPool },
    AuthorizerName = "SnackVotingCognitoAuthorizer"
});

// API Routes
var snacksResource = api.Root.AddResource("api").AddResource("snacks");
snacksResource.AddMethod("GET", lambdaIntegration); // Public
var voteResource = snacksResource.AddResource("{id}").AddResource("vote");
voteResource.AddMethod("POST", lambdaIntegration, new MethodOptions
{
    Authorizer = cognitoAuthorizer,
    AuthorizationType = AuthorizationType.COGNITO
});
```

## 💻 Lambda Function Implementation (.NET 8)

### **Project Structure**
```
src/
├── SnackVoting.csproj              # .NET 8 project with Lambda dependencies
├── Functions/
│   └── SnackHandler.cs             # Main Lambda handler
├── Services/
│   ├── DynamoDbService.cs          # DynamoDB operations
│   └── AuthService.cs              # JWT token validation
├── Models/
│   ├── Snack.cs                    # Snack data model
│   └── VoteRequest.cs              # Vote request model
├── Extensions/
│   └── ServiceExtensions.cs       # Dependency injection setup
└── lambda-package/                 # Build output directory
```

### **Main Lambda Handler (SnackHandler.cs)**
```csharp
public class SnackHandler
{
    private readonly DynamoDbService _dynamoService;
    private readonly AuthService _authService;
    private readonly ILogger<SnackHandler> _logger;

    public async Task<APIGatewayProxyResponse> Handler(APIGatewayProxyRequest request, ILambdaContext context)
    {
        await _dynamoService.SeedDataAsync(); // Idempotent seeding

        return request.HttpMethod.ToUpper() switch
        {
            "GET" when request.Path == "/api/snacks" => await GetSnacks(request),
            "POST" when request.Path.StartsWith("/api/snacks/") && request.Path.EndsWith("/vote") => await VoteForSnack(request),
            _ => CreateResponse(HttpStatusCode.NotFound, new { message = "Endpoint not found" })
        };
    }

    private async Task<APIGatewayProxyResponse> GetSnacks(APIGatewayProxyRequest request)
    {
        var snacks = await _dynamoService.GetAllSnacksAsync();
        return CreateResponse(HttpStatusCode.OK, snacks);
    }

    private async Task<APIGatewayProxyResponse> VoteForSnack(APIGatewayProxyRequest request)
    {
        // Extract snack ID from path
        var pathParts = request.Path.Split('/');
        if (!int.TryParse(pathParts[3], out var snackId))
            return CreateResponse(HttpStatusCode.BadRequest, new { message = "Invalid snack ID" });

        // Validate JWT token
        var authHeader = request.Headers?.TryGetValue("Authorization", out var authValue) == true ? authValue : null;
        var principal = await _authService.ValidateTokenAsync(authHeader);
        if (principal == null)
            return CreateResponse(HttpStatusCode.Unauthorized, new { message = "Invalid token" });

        var userId = _authService.GetUserIdFromToken(principal);
        var updatedSnack = await _dynamoService.VoteForSnackAsync(snackId, userId);
        
        return CreateResponse(HttpStatusCode.OK, updatedSnack);
    }
}
```

### **DynamoDB Service (DynamoDbService.cs)**
```csharp
public class DynamoDbService
{
    public async Task<List<Snack>> GetAllSnacksAsync()
    {
        // Scan snacks table and return ordered list
    }

    public async Task<Snack> VoteForSnackAsync(int snackId, string userId)
    {
        // Check if user already voted
        var hasVoted = await HasUserVotedAsync(userId, snackId);
        if (hasVoted) throw new InvalidOperationException("User has already voted");

        // Atomic increment of vote count
        // Record user vote to prevent duplicates
        // Return updated snack
    }

    public async Task SeedDataAsync()
    {
        // Idempotent seeding of 5 snacks:
        // 1. Cookies - "Chocolate chip cookies" - cookies.jpg
        // 2. Popcorn - "Movie theater snack" - popcorn.jpg  
        // 3. Potato Chips - "Crispy comfort snack" - potato_chips.jpg
        // 4. Pretzels - "Twisted salted snack" - pretzels.jpg
        // 5. Tortilla Chips - "Perfect for dipping" - tortilla_chips.jpg
    }
}
```

### **Authentication Service (AuthService.cs)**
```csharp
public class AuthService
{
    public async Task<ClaimsPrincipal?> ValidateTokenAsync(string token)
    {
        // Remove "Bearer " prefix
        // Parse JWT token to get kid
        // Fetch JWKS from Cognito
        // Validate token signature, issuer, audience, expiration
        // Return ClaimsPrincipal or null
    }

    public string? GetUserIdFromToken(ClaimsPrincipal principal)
    {
        return principal?.FindFirst("sub")?.Value;
    }
}
```

## 🎨 Frontend Implementation (Static Website)

### **File Structure**
```
frontend/
├── index.html                      # Main HTML page
├── app.js                          # JavaScript with Cognito integration
├── styles.css                      # Complete responsive styling
├── cookies.jpg                     # Nova Canvas generated images
├── popcorn.jpg
├── potato_chips.jpg
├── pretzels.jpg
└── tortilla_chips.jpg
```

### **Configuration (app.js)**
```javascript
const CONFIG = {
    API_BASE_URL: 'https://[API-GATEWAY-ID].execute-api.us-east-1.amazonaws.com/prod',
    USER_POOL_ID: 'us-east-1_[POOL-ID]',
    USER_POOL_CLIENT_ID: '[CLIENT-ID]',
    REGION: 'us-east-1',
    S3_IMAGES_URL: 'https://[BUCKET-NAME].s3.us-east-1.amazonaws.com'
};
```

### **Authentication Integration**
```javascript
// Cognito initialization
function initializeCognito() {
    const poolData = {
        UserPoolId: CONFIG.USER_POOL_ID,
        ClientId: CONFIG.USER_POOL_CLIENT_ID
    };
    userPool = new AmazonCognitoIdentity.CognitoUserPool(poolData);
    
    // Check existing session
    currentUser = userPool.getCurrentUser();
    if (currentUser) {
        currentUser.getSession((err, session) => {
            if (session && session.isValid()) {
                // Get user email from attributes
                currentUser.getUserAttributes((err, attributes) => {
                    const emailAttr = attributes.find(attr => attr.getName() === 'email');
                    const displayName = emailAttr ? emailAttr.getValue() : currentUser.getUsername();
                    updateAuthUI(true, displayName);
                });
            }
        });
    }
}

// Sign up function
function signUp(email, password) {
    const attributeList = [
        new AmazonCognitoIdentity.CognitoUserAttribute({
            Name: 'email',
            Value: email
        })
    ];
    
    userPool.signUp(email, password, attributeList, null, (err, result) => {
        if (err) {
            showToast('Sign up failed: ' + err.message, 'error');
            return;
        }
        cognitoUser = result.user;
        showToast('Sign up successful! Please check your email for verification code.', 'success');
        showVerifyForm();
    });
}

// Vote function with JWT token
async function vote() {
    if (!selectedSnackId || !currentUser) return;
    
    const session = await getCurrentSession();
    const token = session.getIdToken().getJwtToken();
    
    const response = await fetch(`${CONFIG.API_BASE_URL}/api/snacks/${selectedSnackId}/vote`, {
        method: 'POST',
        headers: {
            'Authorization': `Bearer ${token}`,
            'Content-Type': 'application/json'
        }
    });
    
    if (response.ok) {
        showToast('Vote submitted successfully!', 'success');
        loadSnacks(); // Refresh results
    }
}
```

### **UI Components (index.html)**
```html
<!DOCTYPE html>
<html lang="en">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Popular Snacks Poll</title>
    <link rel="stylesheet" href="styles.css">
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.0.0/css/all.min.css">
    <script src="https://sdk.amazonaws.com/js/aws-sdk-2.1.24.min.js"></script>
    <script src="https://cdnjs.cloudflare.com/ajax/libs/amazon-cognito-identity-js/6.3.12/amazon-cognito-identity.min.js"></script>
</head>
<body>
    <div class="container">
        <header class="header">
            <div class="header-content">
                <h1 class="title">Popular Snacks Poll</h1>
                <div class="auth-section" id="authSection">
                    <!-- Authentication UI loaded here -->
                </div>
            </div>
        </header>

        <div class="subtitle">
            <p>Choose your favorite snack and vote!</p>
        </div>

        <div class="snacks-container">
            <div class="snacks-grid" id="snacksGrid">
                <!-- Snacks loaded dynamically -->
            </div>
        </div>

        <div class="vote-section">
            <button id="mainVoteBtn" class="main-vote-btn" disabled>
                <i class="fas fa-vote-yea"></i>
                VOTE
            </button>
            <div id="authMessage" class="auth-message" style="display: none;">
                <i class="fas fa-info-circle"></i>
                Please sign in to vote for your favorite snack
            </div>
        </div>

        <div class="results-summary" id="resultsSummary">
            <!-- Results loaded dynamically -->
        </div>
    </div>

    <!-- Authentication Modal -->
    <div id="authModal" class="modal" style="display: none;">
        <div class="modal-content">
            <span class="close" id="closeModal">&times;</span>
            
            <!-- Sign In Form -->
            <div id="signInForm" class="auth-form">
                <h2><i class="fas fa-sign-in-alt"></i> Sign In</h2>
                <form id="signInFormElement">
                    <div class="form-group">
                        <label for="signInEmail">Email:</label>
                        <input type="email" id="signInEmail" required>
                    </div>
                    <div class="form-group">
                        <label for="signInPassword">Password:</label>
                        <input type="password" id="signInPassword" required>
                    </div>
                    <button type="submit" class="auth-btn">
                        <i class="fas fa-sign-in-alt"></i>
                        Sign In
                    </button>
                </form>
                <div class="auth-switch">
                    Don't have an account? <a href="#" id="showSignUp">Sign up</a>
                </div>
            </div>

            <!-- Sign Up Form -->
            <div id="signUpForm" class="auth-form" style="display: none;">
                <h2><i class="fas fa-user-plus"></i> Sign Up</h2>
                <form id="signUpFormElement">
                    <div class="form-group">
                        <label for="signUpEmail">Email:</label>
                        <input type="email" id="signUpEmail" required>
                    </div>
                    <div class="form-group">
                        <label for="signUpPassword">Password:</label>
                        <input type="password" id="signUpPassword" required>
                    </div>
                    <div class="form-group">
                        <label for="confirmPassword">Confirm Password:</label>
                        <input type="password" id="confirmPassword" required>
                    </div>
                    <button type="submit" class="auth-btn">
                        <i class="fas fa-user-plus"></i>
                        Sign Up
                    </button>
                </form>
                <div class="auth-switch">
                    Already have an account? <a href="#" id="showSignIn">Sign in</a>
                </div>
            </div>

            <!-- Email Verification Form -->
            <div id="verifyForm" class="auth-form" style="display: none;">
                <h2><i class="fas fa-envelope-open-text"></i> Verify Email</h2>
                <p>Please enter the verification code sent to your email:</p>
                <form id="verifyFormElement">
                    <div class="form-group">
                        <label for="verificationCode">Verification Code:</label>
                        <input type="text" id="verificationCode" required>
                    </div>
                    <button type="submit" class="auth-btn">
                        <i class="fas fa-check"></i>
                        Verify
                    </button>
                </form>
            </div>
        </div>
    </div>

    <script src="app.js"></script>
</body>
</html>
```

## 🎨 Styling Requirements (styles.css)

### **Key Design Elements**
- **Color Scheme**: Primary blue (#007AFF), light blue (#E8F4FD), professional grays
- **Typography**: Apple system fonts, clean hierarchy
- **Layout**: Centered content, max-width 1200px, responsive grid
- **Cards**: Rounded corners (12px), subtle shadows, hover effects
- **Authentication**: Fixed upper-right positioning, vertical layout
- **Results**: Fixed-width grid layout with right-aligned vote counts
- **Animations**: Smooth transitions, hover effects, vote count updates

### **Responsive Breakpoints**
- **Desktop**: 1200px+ (5 cards in row)
- **Tablet**: 768px-1199px (responsive grid)
- **Mobile**: <768px (stacked layout)

### **Authentication UI Layout**
```css
.auth-section {
    position: absolute;
    top: 10px;
    right: 0;
    display: flex;
    flex-direction: column;
    align-items: flex-end;
    gap: 8px;
    min-width: 200px;
}

.auth-user-info {
    display: block;
    color: #333;
    font-size: 12px;
    text-align: right;
    margin-top: 4px;
    max-width: 200px;
    word-wrap: break-word;
}
```

### **Results Grid Layout**
```css
.result-content {
    display: grid;
    grid-template-columns: 150px 80px 1fr 60px;
    align-items: center;
    gap: 1rem;
}

.result-votes {
    font-weight: 500;
    color: var(--primary-blue);
    font-size: 1rem;
    text-align: right; /* Consistent alignment */
}
```

## 🚀 Deployment Process

### **Prerequisites**
- AWS CLI configured with appropriate permissions
- .NET 8 SDK installed
- AWS CDK CLI installed (`npm install -g aws-cdk`)
- Node.js for CDK

### **Step-by-Step Deployment**

**1. Initialize CDK Project:**
```bash
mkdir infrastructure
cd infrastructure
cdk init app --language csharp
```

**2. Install CDK Dependencies:**
```bash
dotnet add package Amazon.CDK.Lib
dotnet add package Amazon.CDK.AWS.Lambda
dotnet add package Amazon.CDK.AWS.APIGateway
dotnet add package Amazon.CDK.AWS.DynamoDB
dotnet add package Amazon.CDK.AWS.Cognito
dotnet add package Amazon.CDK.AWS.S3
dotnet add package Amazon.CDK.AWS.IAM
```

**3. Build Lambda Function:**
```bash
cd src
dotnet publish -c Release -r linux-arm64 --self-contained false -o lambda-package
```

**4. Deploy Infrastructure:**
```bash
cd infrastructure
cdk deploy
```

**5. Deploy Frontend:**
```bash
cd frontend
aws s3 sync . s3://snack-voting-website-{ACCOUNT}-{REGION} --delete
```

## 📊 Expected Outputs

### **CDK Stack Outputs**
- **WebsiteURL**: S3 static website URL
- **ApiGatewayUrl**: API Gateway endpoint
- **UserPoolId**: Cognito User Pool ID
- **UserPoolClientId**: Cognito User Pool Client ID
- **WebsiteBucketName**: S3 bucket name

### **Cost Estimation**
- **Lambda**: ~$0.20/month (ARM64, 512MB, low traffic)
- **API Gateway**: ~$3.50/month (1M requests)
- **DynamoDB**: ~$1.25/month (on-demand, low usage)
- **S3**: ~$0.50/month (static hosting, images)
- **Cognito**: Free tier (up to 50K MAU)
- **Total**: ~$5.45/month

### **Performance Targets**
- **Page Load**: <3 seconds
- **API Response**: <500ms
- **Lambda Cold Start**: <3 seconds (.NET 8 ARM64)
- **Vote Processing**: <200ms

## 🔒 Security Features

### **Authentication Security**
- **JWT Token Validation**: JWKS-based signature verification
- **Email Verification**: Required for new accounts
- **Session Management**: Secure token storage and refresh
- **CORS Configuration**: Restricted origins and methods

### **Infrastructure Security**
- **IAM Least Privilege**: Minimal permissions for all roles
- **API Gateway Throttling**: Rate limiting to prevent abuse
- **DynamoDB Encryption**: Encryption at rest and in transit
- **S3 Security**: Public read access only for static assets

### **Application Security**
- **Input Validation**: Server-side validation for all inputs
- **Duplicate Vote Prevention**: User-snack composite key tracking
- **Error Handling**: Secure error messages without sensitive data
- **Logging**: Comprehensive logging for audit and debugging

## 🎯 Success Criteria

### **Functional Requirements**
- ✅ Users can register with email verification
- ✅ Users can sign in and sign out
- ✅ Only authenticated users can vote
- ✅ Anonymous users can view results
- ✅ Duplicate votes are prevented
- ✅ Real-time vote count updates
- ✅ Responsive design works on all devices

### **Technical Requirements**
- ✅ Serverless architecture with cost optimization
- ✅ Infrastructure as Code with CDK
- ✅ .NET 8 Lambda with ARM64 architecture
- ✅ JWT-based authentication with Cognito
- ✅ DynamoDB with atomic operations
- ✅ S3 static website hosting

### **Performance Requirements**
- ✅ Sub-second API responses
- ✅ Fast page load times
- ✅ Efficient Lambda cold starts
- ✅ Scalable architecture

This comprehensive prompt provides all the technical specifications, code examples, and deployment instructions needed to generate the complete serverless snack voting application as it currently exists, with proper authentication, cost optimization, and professional design.
