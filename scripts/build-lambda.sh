#!/bin/bash

# Build Lambda Function for .NET 8 ARM64
echo "Building Lambda function..."

cd "$(dirname "$0")/.."

# Clean previous builds
rm -rf src/lambda-package
rm -rf src/bin
rm -rf src/obj

# Build and publish for ARM64
cd src
dotnet publish -c Release -r linux-arm64 --self-contained false -o lambda-package

if [ $? -eq 0 ]; then
    echo "✅ Lambda function built successfully"
    echo "📦 Package location: src/lambda-package"
else
    echo "❌ Lambda function build failed"
    exit 1
fi
