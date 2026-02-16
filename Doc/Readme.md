# Card Optimizer

## Overview

**Card Optimizer** is a smart web application that helps you maximize your credit card rewards by recommending which card to use for every purchase based on current reward multipliers and rotating bonus categories.

## The Problem

Credit card users often have multiple cards with different reward structures:
- Some cards offer 5% back on rotating quarterly categories
- Others provide 3% on dining or travel year-round
- Most have a baseline 1-1.5% on all purchases

**The challenge**: Remembering which card to use for each purchase category to maximize rewards.

## The Solution

Card Optimizer solves this by:
1. **Storing your credit card portfolio** - Add all your cards once
2. **Tracking reward multipliers** - Knows static and rotating category bonuses
3. **Providing instant recommendations** - Select a purchase category, get the best card to use
4. **Handling time-based rewards** - Automatically considers quarterly rotating categories

### Example Scenario

You're at a grocery store. Which card should you use?

**Without Card Optimizer**:
- "Does my Freedom Flex have 5% on groceries this quarter?"
- "Or should I use Sapphire Preferred for 3x points?"
- "Wait, does Unlimited give better rewards?"

**With Card Optimizer**:
1. Open the app
2. Select "Grocery"
3. Get instant answer: "Use **Chase Freedom Flex** for **5x rewards** (rotating category active until 03/31/2026)"

## Key Features

### 🎯 Smart Recommendations
- Select from 9 purchase categories (Gas, Grocery, Dining, Travel, etc.)
- Instantly see which card offers the best rewards
- View alternative cards if the difference is small
- Explanation of why each card is recommended

### 💳 Card Portfolio Management
- Add credit cards from major issuers (currently Chase, expandable)
- Remove cards you no longer use
- Cascading selection: Bank → Card for easy input
- View all your cards with detailed reward descriptions

### 📅 Rotating Category Awareness
- Automatically tracks quarterly 5% categories (e.g., Chase Freedom Flex)
- Filters expired rotating rewards
- Shows active period for time-limited bonuses
- Can be updated via web scraping (future feature)

### 💾 Profile Persistence
- Download your card portfolio as a JSON file
- Upload saved profile to restore cards later
- No authentication required - file-based approach
- Share profiles across devices

### 🔒 Privacy-Focused
- No user accounts or passwords needed
- No personal information collected
- Session-based data storage
- All data stays on your device (except database of public card info)

## Technical Architecture

### Technology Stack
- **Backend**: .NET 9 Razor Pages
- **Database**: SQL Server LocalDB with Entity Framework Core
- **Frontend**: Bootstrap 5, vanilla JavaScript
- **Future**: Playwright for web scraping reward data

### Database Design

**Banks** → **Credit Cards** → **Reward Categories**

Each card can have multiple reward categories with:
- Category type (Gas, Dining, etc.)
- Multiplier (1.5x, 3x, 5x)
- Rotating flag (static or quarterly)
- Effective date range for rotating rewards

### Recommendation Algorithm

```
1. Get user's card list from session
2. Query all reward categories for those cards
3. Filter by selected purchase category
4. Check if rotating categories are currently active (date-based)
5. Sort by highest multiplier
6. Return best card + alternatives
```

## Use Cases

### Primary Use Case: Daily Purchase Decision
**User**: "I'm buying gas. Which card should I use?"
**App**: "Use Chase Freedom Flex for 5x rewards this quarter!"

### Secondary Use Case: Portfolio Management
**User**: "I got a new credit card. Let me add it to track rewards."
**App**: Adds card to virtual wallet, includes it in future recommendations.

### Tertiary Use Case: Quarterly Planning
**User**: "What are the bonus categories this quarter?"
**App**: Shows all active rotating categories across all cards with dates.

## Supported Cards (Launch)

Currently focused on **Chase** cards:
- **Chase Freedom Flex**: 5% rotating quarterly + 3% dining/drugstores + 5% travel + 1% general
- **Chase Freedom Unlimited**: 1.5% everything + 3% dining/drugstores + 5% travel
- **Chase Sapphire Preferred**: 3x dining/grocery/streaming + 2x travel + 1x general
- **Chase Sapphire Reserve**: 3x travel/dining + 1x general

### Future Support
Designed to easily add:
- American Express cards
- Citi cards
- Capital One cards
- Bank of America cards
- Discover cards

## Roadmap

### Phase 1: Core Functionality ✅ (Complete)
- ✅ Card management (add/remove)
- ✅ Recommendation engine
- ✅ Rotating category support
- ✅ Profile import/export
- ✅ Responsive UI

### Phase 2: Web Scraping (Planned)
- 🔲 Playwright-based scraper for Chase website
- 🔲 Admin interface to trigger scraping
- 🔲 Automatic quarterly category updates
- 🔲 Background scheduler for periodic checks

### Phase 3: Multi-Bank Expansion (Planned)
- 🔲 Add American Express cards
- 🔲 Add Citi cards
- 🔲 Bank-specific scrapers
- 🔲 Unified reward comparison across banks

### Phase 4: Advanced Features (Future)
- 🔲 Spending category history
- 🔲 Annual fee vs rewards calculator
- 🔲 Sign-up bonus tracker
- 🔲 Credit utilization monitor
- 🔲 Mobile app version

## Who Is This For?

### Target Users
- **Credit card enthusiasts** who optimize rewards
- **People with 2+ credit cards** struggling to remember which to use
- **Anyone missing out on rewards** by using the wrong card
- **Budget-conscious shoppers** maximizing cash back

### Not For
- People with only one credit card
- Users seeking credit score monitoring (different purpose)
- Those wanting automated payments (different use case)

## Getting Started

See [Setup.md](Setup.md) for detailed installation and usage instructions.

**Quick Start**:
1. Clone the repo and run `dotnet run`
2. Navigate to "My Cards" and add your credit cards
3. Go to Home, select a purchase category
4. See which card gives the best rewards!

## Design Principles

1. **Simplicity**: Clean, focused UI - one question at a time
2. **Speed**: Instant recommendations, no waiting
3. **Privacy**: No accounts, minimal data collection
4. **Extensibility**: Easy to add new banks and cards
5. **Accuracy**: Date-aware rotating categories, verified multipliers

## Contributing

Future contributions welcome for:
- Adding new banks and credit cards
- Improving scraper logic
- UI/UX enhancements
- Mobile app development
- Internationalization

## License

MIT

## Author

Built as a practical tool to solve a real problem: maximizing credit card rewards without mental overhead.

---

**Made with**: .NET 9, Entity Framework Core, Bootstrap 5  
**Status**: Active Development  
**Version**: 1.0.0
