using Amazon.CDK;
using Amazon.CDK.AWS.DynamoDB;
using Amazon.CDK.AWS.Lambda;
using Amazon.CDK.AWS.S3;
using Amazon.CDK.AWS.Cognito;
using Amazon.CDK.AWS.APIGateway;
using Constructs;
using System.Collections.Generic;
using AWS.Solutions.Constructs.CognitoToApiGatewayToLambda;
using AWS.Solutions.Constructs.LambdaToDynamoDB;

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
            // 2. COGNITO + API GATEWAY + LAMBDA (L3 Solutions Construct)
            // ========================================
            var cognitoApiLambda = new CognitoToApiGatewayToLambda(this, "SnackVotingApi", 
                new CognitoToApiGatewayToLambdaProps
                {
                    // Lambda Configuration
                    LambdaFunctionProps = new FunctionProps
                    {
                        Runtime = Runtime.DOTNET_8,
                        Architecture = Architecture.ARM_64,
                        Handler = "SnackVoting::SnackVoting.Functions.SnackHandler::Handler",
                        Code = Code.FromAsset("../src/lambda-package"),
                        MemorySize = 512,
                        Timeout = Duration.Seconds(10),
                        ReservedConcurrentExecutions = 5, // Cost control
                        Environment = new Dictionary<string, string>
                        {
                            ["CORS_ORIGIN"] = websiteBucket.BucketWebsiteUrl
                            // DynamoDB table names will be added after table creation
                        }
                    },

                    // Cognito User Pool Configuration
                    CognitoUserPoolProps = new UserPoolProps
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
                    },

                    // Cognito User Pool Client Configuration
                    CognitoUserPoolClientProps = new UserPoolClientProps
                    {
                        GenerateSecret = false, // Required for JavaScript SDK
                        AuthFlows = new AuthFlow
                        {
                            UserSrp = true,
                            UserPassword = true
                        }
                    },

                    // API Gateway Configuration
                    ApiGatewayProps = new RestApiProps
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
                    }
                });

            // ========================================
            // 3. LAMBDA + DYNAMODB TABLES (L3 Solutions Constructs)
            // ========================================
            
            // Snacks Table
            var snacksData = new LambdaToDynamoDB(this, "SnacksData", new LambdaToDynamoDBProps
            {
                ExistingLambdaObj = cognitoApiLambda.LambdaFunction,
                TableProps = new TableProps
                {
                    TableName = "SnackVoting-Snacks",
                    BillingMode = BillingMode.PAY_PER_REQUEST, // Cost optimization
                    PartitionKey = new Attribute
                    {
                        Name = "id",
                        Type = AttributeType.NUMBER
                    },
                    RemovalPolicy = RemovalPolicy.DESTROY // For development
                }
            });

            // User Votes Table
            var userVotesData = new LambdaToDynamoDB(this, "UserVotesData", new LambdaToDynamoDBProps
            {
                ExistingLambdaObj = cognitoApiLambda.LambdaFunction,
                TableProps = new TableProps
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
                }
            });

            // ========================================
            // 4. UPDATE LAMBDA ENVIRONMENT VARIABLES
            // ========================================
            
            // Add DynamoDB table names to Lambda environment
            cognitoApiLambda.LambdaFunction.AddEnvironment("SNACKS_TABLE_NAME", snacksData.DynamoTable.TableName);
            cognitoApiLambda.LambdaFunction.AddEnvironment("USER_VOTES_TABLE_NAME", userVotesData.DynamoTable.TableName);
            cognitoApiLambda.LambdaFunction.AddEnvironment("USER_POOL_ID", cognitoApiLambda.UserPool.UserPoolId);
            cognitoApiLambda.LambdaFunction.AddEnvironment("USER_POOL_CLIENT_ID", cognitoApiLambda.UserPoolClient.UserPoolClientId);

            // ========================================
            // 5. API ROUTES CONFIGURATION
            // ========================================
            
            // The Solutions Construct creates the basic API structure
            // We need to add our specific routes
            var api = cognitoApiLambda.ApiGateway;
            var lambdaIntegration = new LambdaIntegration(cognitoApiLambda.LambdaFunction);

            // API Routes: /api/snacks
            var apiResource = api.Root.AddResource("api");
            var snacksResource = apiResource.AddResource("snacks");
            
            // GET /api/snacks - Public endpoint (no auth required)
            snacksResource.AddMethod("GET", lambdaIntegration);
            
            // POST /api/snacks/{id}/vote - Protected endpoint (requires auth)
            var voteResource = snacksResource.AddResource("{id}").AddResource("vote");
            voteResource.AddMethod("POST", lambdaIntegration, new MethodOptions
            {
                Authorizer = cognitoApiLambda.CognitoAuthorizer,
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
                Value = cognitoApiLambda.ApiGateway.Url,
                Description = "API Gateway endpoint URL"
            });

            new CfnOutput(this, "UserPoolId", new CfnOutputProps
            {
                Value = cognitoApiLambda.UserPool.UserPoolId,
                Description = "Cognito User Pool ID"
            });

            new CfnOutput(this, "UserPoolClientId", new CfnOutputProps
            {
                Value = cognitoApiLambda.UserPoolClient.UserPoolClientId,
                Description = "Cognito User Pool Client ID"
            });

            new CfnOutput(this, "SnacksTableName", new CfnOutputProps
            {
                Value = snacksData.DynamoTable.TableName,
                Description = "DynamoDB Snacks table name"
            });

            new CfnOutput(this, "UserVotesTableName", new CfnOutputProps
            {
                Value = userVotesData.DynamoTable.TableName,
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
