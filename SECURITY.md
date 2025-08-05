# 🔒 Security Guidelines

## ⚠️ **IMPORTANT: No Credentials in Repository**

This repository has been carefully cleaned to ensure **NO sensitive information** is committed:

### ✅ **What's Safe (Included)**
- ✅ **Source code** - Application logic without secrets
- ✅ **Infrastructure templates** - CDK code with placeholders
- ✅ **Configuration templates** - Example configurations
- ✅ **Documentation** - Public information only
- ✅ **Images and assets** - Non-sensitive media files

### ❌ **What's Excluded (Never Commit)**
- ❌ **AWS Account Numbers** - Filtered out from all files
- ❌ **API Gateway URLs** - Replaced with placeholders
- ❌ **Cognito User Pool IDs** - Replaced with placeholders
- ❌ **Cognito Client IDs** - Replaced with placeholders
- ❌ **Database connection strings** - Not applicable (DynamoDB uses IAM)
- ❌ **AWS Access Keys** - Never stored in code
- ❌ **Personal information** - No PII in repository

## 🛡️ **Security Best Practices**

### **For Developers**
1. **Never commit real configuration values**
2. **Use environment variables** for sensitive data
3. **Review commits** before pushing to ensure no secrets
4. **Use `.gitignore`** to exclude sensitive files
5. **Rotate credentials** if accidentally committed

### **For Deployment**
1. **Create your own AWS resources** - Don't reuse others' infrastructure
2. **Use unique names** for S3 buckets and other resources
3. **Configure proper IAM permissions** - Least privilege principle
4. **Enable CloudTrail logging** for audit trails
5. **Use HTTPS everywhere** - No plain HTTP connections

### **Configuration Security**
```bash
# ✅ CORRECT: Use placeholders in committed files
API_BASE_URL: 'https://YOUR-API-GATEWAY-ID.execute-api.YOUR-REGION.amazonaws.com/prod'

# ❌ WRONG: Never commit real values
API_BASE_URL: 'https://aqqb1ttwod.execute-api.us-east-1.amazonaws.com/prod'
```

## 🔍 **Security Features Implemented**

### **Authentication & Authorization**
- ✅ **JWT Token Validation** - Cognito JWKS-based verification
- ✅ **Email Verification** - Required for account activation
- ✅ **Session Management** - Secure token storage
- ✅ **Protected Endpoints** - Authentication required for voting

### **Infrastructure Security**
- ✅ **IAM Least Privilege** - Minimal required permissions
- ✅ **CORS Configuration** - Proper cross-origin settings
- ✅ **API Rate Limiting** - Throttling to prevent abuse
- ✅ **HTTPS Enforcement** - Secure communication only

### **Data Protection**
- ✅ **Input Validation** - All API inputs validated
- ✅ **SQL Injection Prevention** - DynamoDB with parameterized queries
- ✅ **XSS Protection** - Proper output encoding
- ✅ **Duplicate Vote Prevention** - User-based voting limits

## 🚨 **If You Find Sensitive Data**

If you discover any sensitive information in this repository:

1. **DO NOT** use the credentials
2. **Report immediately** by opening an issue
3. **Provide details** about the location and type of data
4. **Suggest remediation** if possible

## 📞 **Security Contact**

For security-related issues:
- **GitHub Issues**: [Report Security Issue](https://github.com/michlin0825/SnackVotingApp_Cognito_2025-07-27/issues)
- **Email**: Create an issue instead of email for transparency

## 🔄 **Security Updates**

This repository is regularly scanned for:
- Hardcoded credentials
- Sensitive configuration data
- Personal identifiable information (PII)
- AWS resource identifiers

**Last Security Review**: August 5, 2025

---

**Remember**: Security is everyone's responsibility! 🛡️
