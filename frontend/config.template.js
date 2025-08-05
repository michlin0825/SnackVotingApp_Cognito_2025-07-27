// Configuration Template - Copy to config.js and update with your deployed values
const CONFIG = {
    API_BASE_URL: 'https://YOUR-API-GATEWAY-ID.execute-api.YOUR-REGION.amazonaws.com/prod',
    USER_POOL_ID: 'YOUR-REGION_XXXXXXXXX',
    USER_POOL_CLIENT_ID: 'YOUR-CLIENT-ID',
    REGION: 'YOUR-REGION',
    S3_IMAGES_URL: 'https://YOUR-BUCKET-NAME.s3.YOUR-REGION.amazonaws.com'
};

// Export for use in app.js
if (typeof module !== 'undefined' && module.exports) {
    module.exports = CONFIG;
}
