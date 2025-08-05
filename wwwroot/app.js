class SnackVotingApp {
    constructor() {
        this.snacks = [];
        this.selectedSnackId = null;
    }

    async initializeApp() {
        console.log('Initializing Popular Snacks Poll App...');
        
        await this.loadSnacks();
        this.setupEventListeners();
        this.renderSnacks();
        this.updateResults();
    }

    async loadSnacks() {
        try {
            console.log('Fetching snacks from API...');
            const response = await fetch('/api/snacks');
            
            if (!response.ok) {
                throw new Error(`HTTP error! status: ${response.status}`);
            }
            
            this.snacks = await response.json();
            console.log('Snacks loaded:', this.snacks);
        } catch (error) {
            console.error('Error loading snacks:', error);
            this.showToast('Failed to load snacks. Please refresh the page.', 'error');
        }
    }

    setupEventListeners() {
        const voteBtn = document.getElementById('mainVoteBtn');
        if (voteBtn) {
            voteBtn.addEventListener('click', () => this.submitVote());
        }
    }

    renderSnacks() {
        const snacksGrid = document.getElementById('snacksGrid');
        if (!snacksGrid) return;

        snacksGrid.innerHTML = '';

        this.snacks.forEach(snack => {
            const snackCard = document.createElement('div');
            snackCard.className = 'snack-card';
            snackCard.dataset.snackId = snack.id;
            
            snackCard.innerHTML = `
                <div class="snack-image-container">
                    <img src="${snack.imageUrl}" alt="${snack.name}" class="snack-image">
                    <div class="vote-badge" id="voteBadge${snack.id}">${snack.voteCount}</div>
                </div>
                <div class="snack-info">
                    <h3 class="snack-name">${snack.name}</h3>
                    <p class="snack-description">${snack.description}</p>
                </div>
            `;

            snackCard.addEventListener('click', () => this.selectSnack(snack.id));
            snacksGrid.appendChild(snackCard);
        });
    }

    selectSnack(snackId) {
        this.selectedSnackId = snackId;
        this.updateSnackSelection();
        this.updateVoteButtonState();
    }

    updateSnackSelection() {
        // Remove previous selection
        document.querySelectorAll('.snack-card').forEach(card => {
            card.classList.remove('selected');
        });

        // Add selection to current snack
        if (this.selectedSnackId) {
            const selectedCard = document.querySelector(`[data-snack-id="${this.selectedSnackId}"]`);
            if (selectedCard) {
                selectedCard.classList.add('selected');
            }
        }
    }

    updateVoteButtonState() {
        const voteBtn = document.getElementById('mainVoteBtn');
        if (voteBtn) {
            voteBtn.disabled = !this.selectedSnackId;
        }
    }

    async submitVote() {
        if (!this.selectedSnackId) {
            this.showToast('Please select a snack first!', 'error');
            return;
        }

        try {
            console.log('Submitting vote for snack:', this.selectedSnackId);
            
            const response = await fetch(`/api/snacks/${this.selectedSnackId}/vote`, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json'
                }
            });

            if (!response.ok) {
                throw new Error(`HTTP error! status: ${response.status}`);
            }

            const updatedSnack = await response.json();
            console.log('Vote submitted successfully:', updatedSnack);

            // Update the snack in our local array
            const snackIndex = this.snacks.findIndex(s => s.id === this.selectedSnackId);
            if (snackIndex !== -1) {
                this.snacks[snackIndex] = updatedSnack;
            }

            // Update UI
            this.updateVoteBadge(this.selectedSnackId, updatedSnack.voteCount);
            this.updateResults();
            
            // Reset selection
            this.selectedSnackId = null;
            this.updateSnackSelection();
            this.updateVoteButtonState();

            this.showToast(`Vote submitted for ${updatedSnack.name}!`, 'success');

        } catch (error) {
            console.error('Error submitting vote:', error);
            this.showToast('Failed to submit vote. Please try again.', 'error');
        }
    }

    updateVoteBadge(snackId, voteCount) {
        const badge = document.getElementById(`voteBadge${snackId}`);
        if (badge) {
            badge.textContent = voteCount;
            badge.classList.add('updated');
            setTimeout(() => badge.classList.remove('updated'), 300);
        }
    }

    updateResults() {
        const resultsContainer = document.getElementById('resultsContainer');
        if (!resultsContainer) return;

        // Calculate total votes
        const totalVotes = this.snacks.reduce((sum, snack) => sum + snack.voteCount, 0);

        if (totalVotes === 0) {
            resultsContainer.innerHTML = '<p class="no-votes">No votes yet. Be the first to vote!</p>';
            return;
        }

        // Sort snacks by vote count (descending)
        const sortedSnacks = [...this.snacks].sort((a, b) => b.voteCount - a.voteCount);

        // Create total votes display and results
        const totalVotesHtml = `<div class="total-votes">Total Votes: ${totalVotes}</div>`;
        
        const resultsHtml = sortedSnacks.map((snack, index) => {
            const percentage = totalVotes > 0 ? Math.round((snack.voteCount / totalVotes) * 100) : 0;
            const rankEmoji = index === 0 ? '🥇' : index === 1 ? '🥈' : index === 2 ? '🥉' : '📊';
            
            return `
                <div class="result-item">
                    <div class="result-name">${rankEmoji} ${snack.name}</div>
                    <div class="result-bar-container">
                        <div class="result-bar" style="width: ${percentage}%"></div>
                    </div>
                    <div class="result-percentage">${percentage}% (${snack.voteCount})</div>
                </div>
            `;
        }).join('');

        resultsContainer.innerHTML = totalVotesHtml + resultsHtml;
    }

    showToast(message, type = 'info') {
        const toast = document.getElementById('toast');
        if (!toast) return;

        toast.textContent = message;
        toast.className = `toast ${type} show`;

        setTimeout(() => {
            toast.classList.remove('show');
        }, 3000);
    }
}

// Initialize the app when DOM is loaded
document.addEventListener('DOMContentLoaded', () => {
    console.log('DOM loaded, initializing Popular Snacks Poll App...');
    window.app = new SnackVotingApp();
    window.app.initializeApp();
});
