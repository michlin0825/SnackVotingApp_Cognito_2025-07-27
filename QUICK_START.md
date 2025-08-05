# ⚡ Quick Start Guide

## 🎯 **TL;DR - Deploy in 3 Commands**

```bash
git clone https://github.com/michlin0825/SnackVotingApp_Cognito_2025-07-27.git
cd SnackVotingApp_Cognito_2025-07-27
./deploy-complete.sh
```

**That's it!** The script will prompt for your AWS region and handle everything else.

---

## 📋 **What You Need**

### **Before Starting:**
- ✅ AWS CLI configured (`aws configure`)
- ✅ .NET 8 SDK installed
- ✅ Node.js/npm installed (for CDK)

### **During Deployment:**
- 🌍 **AWS Region** (only thing you need to specify)

### **Auto-Generated:**
- 🆔 AWS Account ID
- 🔗 API Gateway URLs  
- 🔐 Cognito User Pool IDs
- 🪣 S3 Bucket names
- ⚙️ All configuration files

---

## ⏱️ **Timeline**

| Step | Duration | What Happens |
|------|----------|--------------|
| Prerequisites Check | 30 seconds | Verify tools installed |
| Infrastructure Deploy | 15-20 minutes | CDK creates AWS resources |
| Configuration Extract | 30 seconds | Get values from CloudFormation |
| Lambda Build | 1-2 minutes | Compile .NET 8 function |
| Frontend Deploy | 30 seconds | Upload files to S3 |
| **Total** | **~20 minutes** | **Complete working app** |

---

## 🎮 **After Deployment**

1. **Visit the URL** shown at the end of deployment
2. **Sign up** with your email address  
3. **Check email** for verification code
4. **Sign in** and start voting!

---

## 🔧 **Troubleshooting**

### **Common Issues:**

**"AWS CLI not configured"**
```bash
aws configure
# Enter your AWS Access Key ID, Secret, Region, Output format
```

**".NET SDK not found"**
```bash
# Download from: https://dotnet.microsoft.com/download/dotnet/8.0
```

**"CDK bootstrap required"**
```bash
# The script handles this automatically, but if needed:
cdk bootstrap
```

**"Permission denied"**
```bash
# Make script executable:
chmod +x deploy-complete.sh
```

---

## 🧹 **Cleanup**

To remove all AWS resources:
```bash
cd infrastructure
cdk destroy
```

---

## 📞 **Need Help?**

- 📖 **Detailed Guide**: [DEPLOYMENT_COMPLETE.md](DEPLOYMENT_COMPLETE.md)
- 🔒 **Security Info**: [SECURITY.md](SECURITY.md)  
- 🐛 **Issues**: [GitHub Issues](https://github.com/michlin0825/SnackVotingApp_Cognito_2025-07-27/issues)

---

**🎉 Ready to deploy? Run `./deploy-complete.sh` and you'll be voting on snacks in 20 minutes!**
