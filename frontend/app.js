// Configuration - Replace with your deployed values
// Copy from config.template.js and update with your CDK outputs
const CONFIG = {
    API_BASE_URL: 'https://YOUR-API-GATEWAY-ID.execute-api.YOUR-REGION.amazonaws.com/prod',
    USER_POOL_ID: 'YOUR-REGION_XXXXXXXXX',
    USER_POOL_CLIENT_ID: 'YOUR-CLIENT-ID',
    REGION: 'YOUR-REGION',
    S3_IMAGES_URL: 'https://YOUR-BUCKET-NAME.s3.YOUR-REGION.amazonaws.com'
};

// Global variables
let selectedSnackId = null;
let currentUser = null;
let userPool = null;
let cognitoUser = null;

// Initialize Cognito
function initializeCognito() {
    const poolData = {
        UserPoolId: CONFIG.USER_POOL_ID,
        ClientId: CONFIG.USER_POOL_CLIENT_ID
    };
    userPool = new AmazonCognitoIdentity.CognitoUserPool(poolData);
    
    // Check if user is already authenticated
    currentUser = userPool.getCurrentUser();
    if (currentUser) {
        currentUser.getSession((err, session) => {
            if (err) {
                console.error('Error getting session:', err);
                updateAuthUI(false);
                return;
            }
            if (session.isValid()) {
                // Get user attributes to display email instead of user ID
                currentUser.getUserAttributes((err, attributes) => {
                    if (err) {
                        console.error('Error getting user attributes:', err);
                        updateAuthUI(true, currentUser.getUsername());
                        return;
                    }
                    
                    // Find email attribute
                    const emailAttr = attributes.find(attr => attr.getName() === 'email');
                    const displayName = emailAttr ? emailAttr.getValue() : currentUser.getUsername();
                    updateAuthUI(true, displayName);
                });
            } else {
                updateAuthUI(false);
            }
        });
    } else {
        updateAuthUI(false);
    }
}

// Update authentication UI
function updateAuthUI(isAuthenticated, username = '') {
    const authSection = document.getElementById('authSection');
    const authMessage = document.getElementById('authMessage');
    const voteBtn = document.getElementById('mainVoteBtn');
    
    if (isAuthenticated) {
        authSection.innerHTML = `
            <div class="auth-user-info">
                <i class="fas fa-user-circle"></i>
                <span>Welcome, ${username}</span>
            </div>
            <button class="auth-btn-small" onclick="signOut()">
                <i class="fas fa-sign-out-alt"></i>
                Sign Out
            </button>
        `;
        authMessage.style.display = 'none';
        // Vote button will be enabled when a snack is selected
    } else {
        authSection.innerHTML = `
            <button class="auth-btn-small" onclick="showAuthModal()">
                <i class="fas fa-sign-in-alt"></i>
                Sign In
            </button>
        `;
        authMessage.style.display = selectedSnackId ? 'block' : 'none';
        voteBtn.disabled = true;
    }
}

// Show authentication modal
function showAuthModal() {
    document.getElementById('authModal').style.display = 'block';
    showSignInForm();
}

// Hide authentication modal
function hideAuthModal() {
    document.getElementById('authModal').style.display = 'none';
}

// Show sign in form
function showSignInForm() {
    document.getElementById('signInForm').style.display = 'block';
    document.getElementById('signUpForm').style.display = 'none';
    document.getElementById('verifyForm').style.display = 'none';
}

// Show sign up form
function showSignUpForm() {
    document.getElementById('signInForm').style.display = 'none';
    document.getElementById('signUpForm').style.display = 'block';
    document.getElementById('verifyForm').style.display = 'none';
}

// Show verification form
function showVerifyForm() {
    document.getElementById('signInForm').style.display = 'none';
    document.getElementById('signUpForm').style.display = 'none';
    document.getElementById('verifyForm').style.display = 'block';
}

// Sign up user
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

// Verify email
function verifyEmail(verificationCode) {
    if (!cognitoUser) {
        showToast('No user to verify', 'error');
        return;
    }

    cognitoUser.confirmRegistration(verificationCode, true, (err, result) => {
        if (err) {
            showToast('Verification failed: ' + err.message, 'error');
            return;
        }
        showToast('Email verified successfully! You can now sign in.', 'success');
        showSignInForm();
    });
}

// Resend verification code
function resendVerificationCode() {
    if (!cognitoUser) {
        showToast('No user to resend code to', 'error');
        return;
    }

    cognitoUser.resendConfirmationCode((err, result) => {
        if (err) {
            showToast('Failed to resend code: ' + err.message, 'error');
            return;
        }
        showToast('Verification code sent to your email', 'success');
    });
}

// Sign in user
function signIn(email, password) {
    const authenticationData = {
        Username: email,
        Password: password
    };
    
    const authenticationDetails = new AmazonCognitoIdentity.AuthenticationDetails(authenticationData);
    
    const userData = {
        Username: email,
        Pool: userPool
    };
    
    cognitoUser = new AmazonCognitoIdentity.CognitoUser(userData);
    
    cognitoUser.authenticateUser(authenticationDetails, {
        onSuccess: (result) => {
            currentUser = cognitoUser;
            updateAuthUI(true, email);
            hideAuthModal();
            showToast('Signed in successfully!', 'success');
        },
        onFailure: (err) => {
            showToast('Sign in failed: ' + err.message, 'error');
        }
    });
}

// Sign out user
function signOut() {
    if (currentUser) {
        currentUser.signOut();
        currentUser = null;
        cognitoUser = null;
        updateAuthUI(false);
        showToast('Signed out successfully', 'success');
    }
}

// Get authentication token
function getAuthToken() {
    return new Promise((resolve, reject) => {
        if (!currentUser) {
            reject('No authenticated user');
            return;
        }
        
        currentUser.getSession((err, session) => {
            if (err) {
                reject(err);
                return;
            }
            
            if (session.isValid()) {
                resolve(session.getIdToken().getJwtToken());
            } else {
                reject('Invalid session');
            }
        });
    });
}

// API calls
async function fetchSnacks() {
    try {
        const response = await fetch(`${CONFIG.API_BASE_URL}/api/snacks`);
        if (!response.ok) {
            throw new Error(`HTTP error! status: ${response.status}`);
        }
        const snacks = await response.json();
        return snacks;
    } catch (error) {
        console.error('Error fetching snacks:', error);
        showToast('Failed to load snacks', 'error');
        return [];
    }
}

async function voteForSnack(snackId) {
    try {
        const token = await getAuthToken();
        const response = await fetch(`${CONFIG.API_BASE_URL}/api/snacks/${snackId}/vote`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'Authorization': `Bearer ${token}`
            }
        });
        
        if (!response.ok) {
            const errorData = await response.json();
            throw new Error(errorData.message || `HTTP error! status: ${response.status}`);
        }
        
        const updatedSnack = await response.json();
        return updatedSnack;
    } catch (error) {
        console.error('Error voting:', error);
        throw error;
    }
}

// UI functions
function displaySnacks(snacks) {
    const grid = document.getElementById('snacksGrid');
    grid.innerHTML = '';
    
    snacks.forEach(snack => {
        const snackCard = document.createElement('div');
        snackCard.className = 'snack-card';
        snackCard.onclick = () => selectSnack(snack.id);
        
        snackCard.innerHTML = `
            <div class="snack-image-container">
                <img src="${CONFIG.S3_IMAGES_URL}/${snack.imageUrl}" alt="${snack.name}" class="snack-image">
            </div>
            <div class="snack-info">
                <h3 class="snack-name">${snack.name}</h3>
                <p class="snack-description">${snack.description}</p>
            </div>
        `;
        
        grid.appendChild(snackCard);
    });
}

function selectSnack(snackId) {
    // Remove previous selection
    document.querySelectorAll('.snack-card').forEach(card => {
        card.classList.remove('selected');
    });
    
    // Add selection to clicked card
    event.currentTarget.classList.add('selected');
    selectedSnackId = snackId;
    
    const voteBtn = document.getElementById('mainVoteBtn');
    const authMessage = document.getElementById('authMessage');
    
    if (currentUser) {
        voteBtn.disabled = false;
        authMessage.style.display = 'none';
    } else {
        voteBtn.disabled = true;
        authMessage.style.display = 'block';
    }
}

function displayResults(snacks) {
    const container = document.getElementById('resultsContainer');
    container.innerHTML = '';
    
    // Sort snacks by vote count (descending)
    const sortedSnacks = [...snacks].sort((a, b) => b.voteCount - a.voteCount);
    const totalVotes = sortedSnacks.reduce((sum, snack) => sum + snack.voteCount, 0);
    
    sortedSnacks.forEach((snack, index) => {
        const percentage = totalVotes > 0 ? (snack.voteCount / totalVotes * 100) : 0;
        
        const resultItem = document.createElement('div');
        resultItem.className = 'result-item';
        
        // Add medal for top 3
        let medal = '';
        if (index === 0 && snack.voteCount > 0) medal = '🥇';
        else if (index === 1 && snack.voteCount > 0) medal = '🥈';
        else if (index === 2 && snack.voteCount > 0) medal = '🥉';
        
        resultItem.innerHTML = `
            <div class="result-content">
                <span class="result-name">${medal} ${snack.name}</span>
                <span class="result-votes">${snack.voteCount} votes</span>
                <div class="result-bar-container">
                    <div class="result-bar" style="width: ${percentage}%"></div>
                </div>
                <span class="result-percentage">${percentage.toFixed(1)}%</span>
            </div>
        `;
        
        container.appendChild(resultItem);
    });
}

async function handleVote() {
    if (!selectedSnackId) {
        showToast('Please select a snack first', 'error');
        return;
    }
    
    if (!currentUser) {
        showAuthModal();
        return;
    }
    
    try {
        const voteBtn = document.getElementById('mainVoteBtn');
        voteBtn.disabled = true;
        voteBtn.innerHTML = '<i class="fas fa-spinner fa-spin"></i> VOTING...';
        
        await voteForSnack(selectedSnackId);
        showToast('Vote cast successfully!', 'success');
        
        // Refresh data
        await loadSnacks();
        
        // Reset selection
        selectedSnackId = null;
        document.querySelectorAll('.snack-card').forEach(card => {
            card.classList.remove('selected');
        });
        
    } catch (error) {
        showToast(error.message || 'Failed to cast vote', 'error');
    } finally {
        const voteBtn = document.getElementById('mainVoteBtn');
        voteBtn.innerHTML = '<i class="fas fa-vote-yea"></i> VOTE';
        voteBtn.disabled = true;
    }
}

async function loadSnacks() {
    const snacks = await fetchSnacks();
    displaySnacks(snacks);
    displayResults(snacks);
}

function showToast(message, type = 'info') {
    const toast = document.getElementById('toast');
    toast.textContent = message;
    toast.className = `toast ${type} show`;
    
    setTimeout(() => {
        toast.classList.remove('show');
    }, 3000);
}

// Event listeners
document.addEventListener('DOMContentLoaded', () => {
    // Initialize Cognito
    initializeCognito();
    
    // Load initial data
    loadSnacks();
    
    // Vote button
    document.getElementById('mainVoteBtn').addEventListener('click', handleVote);
    
    // Modal events
    document.getElementById('closeModal').addEventListener('click', hideAuthModal);
    document.getElementById('showSignUp').addEventListener('click', (e) => {
        e.preventDefault();
        showSignUpForm();
    });
    document.getElementById('showSignIn').addEventListener('click', (e) => {
        e.preventDefault();
        showSignInForm();
    });
    
    // Form submissions
    document.getElementById('signInFormElement').addEventListener('submit', (e) => {
        e.preventDefault();
        const email = document.getElementById('signInEmail').value;
        const password = document.getElementById('signInPassword').value;
        signIn(email, password);
    });
    
    document.getElementById('signUpFormElement').addEventListener('submit', (e) => {
        e.preventDefault();
        const email = document.getElementById('signUpEmail').value;
        const password = document.getElementById('signUpPassword').value;
        const confirmPassword = document.getElementById('confirmPassword').value;
        
        if (password !== confirmPassword) {
            showToast('Passwords do not match', 'error');
            return;
        }
        
        signUp(email, password);
    });
    
    document.getElementById('verifyFormElement').addEventListener('submit', (e) => {
        e.preventDefault();
        const code = document.getElementById('verificationCode').value;
        verifyEmail(code);
    });
    
    document.getElementById('resendCode').addEventListener('click', (e) => {
        e.preventDefault();
        resendVerificationCode();
    });
    
    // Close modal when clicking outside
    window.addEventListener('click', (e) => {
        const modal = document.getElementById('authModal');
        if (e.target === modal) {
            hideAuthModal();
        }
    });
    
    // Auto-refresh results every 30 seconds
    setInterval(loadSnacks, 30000);
});

// Make functions globally available
window.showAuthModal = showAuthModal;
window.signOut = signOut;
