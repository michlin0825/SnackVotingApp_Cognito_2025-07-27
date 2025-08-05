using Amazon.CDK;
using Amazon.CDK.AWS.APIGateway;
using Amazon.CDK.AWS.Cognito;
using Amazon.CDK.AWS.DynamoDB;
using Amazon.CDK.AWS.IAM;
using Amazon.CDK.AWS.Lambda;
using Amazon.CDK.AWS.S3;
using Constructs;
using System.Collections.Generic;

namespace Infrastructure
{
    public class InfrastructureStack : Stack
    {
        internal InfrastructureStack(Construct scope, string id, IStackProps props = null) : base(scope, id, props)
        {
            // ========================================
            // 1. S3 BUCKET FOR STATIC WEBSITE HOSTING
            // ========================================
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
                RemovalPolicy = RemovalPolicy.DESTROY // For development
            });

            // ========================================
            // 2. DYNAMODB TABLE FOR SNACK DATA
            // ========================================
            var snacksTable = new Table(this, "SnacksTable", new TableProps
            {
                TableName = "SnackVoting-Snacks",
                BillingMode = BillingMode.PAY_PER_REQUEST, // Cost optimization
                PartitionKey = new Attribute
                {
                    Name = "id",
                    Type = AttributeType.NUMBER
                },
                RemovalPolicy = RemovalPolicy.DESTROY // For development
            });

            // Optional: User votes table to prevent duplicate voting
            var userVotesTable = new Table(this, "UserVotesTable", new TableProps
            {
                TableName = "SnackVoting-UserVotes",
                BillingMode = BillingMode.PAY_PER_REQUEST,
                PartitionKey = new Attribute
                {
                    Name = "userId",
                    Type = AttributeType.STRING
                },
                SortKey = new Attribute
                {
                    Name = "snackId",
                    Type = AttributeType.NUMBER
                },
                RemovalPolicy = RemovalPolicy.DESTROY
            });

            // ========================================
            // 3. COGNITO USER POOL FOR AUTHENTICATION
            // ========================================
            var userPool = new UserPool(this, "SnackVotingUserPool", new UserPoolProps
            {
                UserPoolName = "SnackVotingUsers",
                SignInAliases = new SignInAliases
                {
                    Email = true
                },
                SelfSignUpEnabled = true,
                Mfa = Mfa.OFF, // Cost optimization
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
                AutoVerify = new AutoVerifiedAttrs
                {
                    Email = true
                }
            });

            var userPoolClient = new UserPoolClient(this, "SnackVotingUserPoolClient", new UserPoolClientProps
            {
                UserPool = userPool,
                GenerateSecret = false, // Required for JavaScript SDK
                AuthFlows = new AuthFlow
                {
                    UserSrp = true,
                    UserPassword = true
                }
            });

            // ========================================
            // 4. LAMBDA FUNCTION (SINGLE FUNCTION WITH ROUTING)
            // ========================================
            var lambdaRole = new Role(this, "SnackVotingLambdaRole", new RoleProps
            {
                AssumedBy = new ServicePrincipal("lambda.amazonaws.com"),
                ManagedPolicies = new IManagedPolicy[]
                {
                    ManagedPolicy.FromAwsManagedPolicyName("service-role/AWSLambdaBasicExecutionRole")
                }
            });

            // Grant DynamoDB permissions
            snacksTable.GrantReadWriteData(lambdaRole);
            userVotesTable.GrantReadWriteData(lambdaRole);

            var snackFunction = new Function(this, "SnackVotingFunction", new FunctionProps
            {
                Runtime = Runtime.DOTNET_8, // .NET 8 as specified
                Architecture = Architecture.ARM_64, // Cost optimization
                Handler = "SnackVoting::SnackVoting.Functions.SnackHandler::Handler",
                Code = Code.FromAsset("../src/lambda-package"), // Will be created during build
                MemorySize = 512, // Start small for cost optimization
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
                ReservedConcurrentExecutions = 5 // Prevent cost spikes
            });

            // ========================================
            // 5. API GATEWAY (REGIONAL FOR COST OPTIMIZATION)
            // ========================================
            var api = new RestApi(this, "SnackVotingApi", new RestApiProps
            {
                RestApiName = "SnackVotingAPI",
                Description = "API for Snack Voting Application",
                EndpointConfiguration = new EndpointConfiguration
                {
                    Types = new EndpointType[] { EndpointType.REGIONAL } // Cost optimization
                },
                DefaultCorsPreflightOptions = new CorsOptions
                {
                    AllowOrigins = new string[] { "*" },
                    AllowMethods = new string[] { "GET", "POST", "OPTIONS" },
                    AllowHeaders = new string[] { "Content-Type", "Authorization" }
                },
                DeployOptions = new StageOptions
                {
                    ThrottlingRateLimit = 100, // Prevent abuse
                    ThrottlingBurstLimit = 200
                }
            });

            // Cognito Authorizer
            var cognitoAuthorizer = new CognitoUserPoolsAuthorizer(this, "SnackVotingAuthorizer", new CognitoUserPoolsAuthorizerProps
            {
                CognitoUserPools = new IUserPool[] { userPool },
                AuthorizerName = "SnackVotingCognitoAuthorizer"
            });

            // Lambda integration
            var lambdaIntegration = new LambdaIntegration(snackFunction);

            // API Routes
            var snacksResource = api.Root.AddResource("api").AddResource("snacks");
            
            // GET /api/snacks - Public endpoint (no auth required)
            snacksResource.AddMethod("GET", lambdaIntegration);
            
            // POST /api/snacks/{id}/vote - Protected endpoint (requires auth)
            var voteResource = snacksResource.AddResource("{id}").AddResource("vote");
            voteResource.AddMethod("POST", lambdaIntegration, new MethodOptions
            {
                Authorizer = cognitoAuthorizer,
                AuthorizationType = AuthorizationType.COGNITO
            });

            // ========================================
            // 6. OUTPUTS FOR FRONTEND CONFIGURATION
            // ========================================
            new CfnOutput(this, "WebsiteURL", new CfnOutputProps
            {
                Value = websiteBucket.BucketWebsiteUrl,
                Description = "URL for the static website"
            });

            new CfnOutput(this, "WebsiteBucketName", new CfnOutputProps
            {
                Value = websiteBucket.BucketName,
                Description = "S3 bucket name for static website"
            });

            new CfnOutput(this, "ApiGatewayUrl", new CfnOutputProps
            {
                Value = api.Url,
                Description = "API Gateway endpoint URL"
            });

            new CfnOutput(this, "UserPoolId", new CfnOutputProps
            {
                Value = userPool.UserPoolId,
                Description = "Cognito User Pool ID"
            });

            new CfnOutput(this, "UserPoolClientId", new CfnOutputProps
            {
                Value = userPoolClient.UserPoolClientId,
                Description = "Cognito User Pool Client ID"
            });

            new CfnOutput(this, "SnacksTableName", new CfnOutputProps
            {
                Value = snacksTable.TableName,
                Description = "DynamoDB Snacks table name"
            });

            new CfnOutput(this, "UserVotesTableName", new CfnOutputProps
            {
                Value = userVotesTable.TableName,
                Description = "DynamoDB User Votes table name"
            });

            new CfnOutput(this, "Region", new CfnOutputProps
            {
                Value = Region,
                Description = "AWS Region"
            });
        }
    }
}
