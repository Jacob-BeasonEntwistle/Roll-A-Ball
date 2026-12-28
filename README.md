# Roll-A-Ball

*Developed by Jacob Beason Entwistle as part of a Mobile Game Development module.*

<!-- Include picture/GIF of gameplay -->
[![A demonstration showing the player attempting to collect coins while dodging moving laser gates.](./media/Roll-A-Ball_demo_gif.gif)](https://youtu.be/iqA_SHfgU64)
*Figure 1 - A brief gameplay clip of a player trying to collect coins and dodge the moving laser gates (click to see a full video).*

## Overview

Roll-A-Ball (play on words for rollable) is an **Arcade/Survival** game where you must try to survive as long as possible and collect as many coins as you can. You must dodge obstacles like lasers as you only have 3 lives.

The game uses your phones built-in gyroscope to tilt a board in order to roll the player (the ball). The rotation of the board is clamped at 35 degrees in 4 directions: forward, back, left and right.

The UI in the gameplay is fairly straightforward presenting the player with their survival time, the number of hearts remaining, the current coins collected, a pause button in the top right and a gyro recalibration button in the top left.

<!-- Maybe show a mock visual of the UI here -->
![A mock visual of the main menu's UI showing the title and the following buttons: shop, play, settings, exit](./media/mockup_mainmenu.png)

*Figure 2 - An early mock version of the main menu screen showing the shop icon, the title, and the three main buttons: play, settings and exit.*

(Exit button was later removed because most mobile users just use mobile OS UI to exit games)

## Architecture & Design Patterns

The C# scripts are organised using clean Object-Oriented Programming (OOP) principles as seen by the individual parts that make up the core gameplay. 

<!-- Show screenshot of gyro input code & comments -->
![A code snippet of how the gyro input gets fed into the transform of the board](./media/gyroinput_code_snippet.png)
*Figure 3 - A snippet of code from the gyroscope input script showing how the current rotation gets captured and applied to the boards rotational position.*

The gyroscope input script receives data from the gyroscope and applies transforms to the board. The player then rolls around the board due to the gravity and physics of the rigidbody while also being affected by other elements such as the laser gates which interact with the player's collider. 

## Specifications

Unity Version: `6000.3.27f2`

Target Platform & OS: `Android 7.1 "Nougat"` or higher (Minimum API Level 25)

Screen Orientation: `Landscape` (Locked)

Input Hardware Required: `Mobile Gyroscope`

## Frameworks & External Services
### Unity Analytics
* `coin_collected` - Logs every time a coin is collected; logs the rarity of the coin too

* `difficulty_increased` - Logs every time the difficulty is increased; logs the current difficulty too

* `game_ended` - Logs game stats every time the game ends; current difficulty, number of coins collected, current gamemode, and the reason the game ended (game won, game lost, quit via pause menu, restarted game)

* `item_purchased` - Logs every time you purchase an item; logs the item type, how much is cost, and how many of the item the player already has

* `session_time` - Logs the session time spent on each section of the game; the name of the section and the duration spent on it

* `shop_opened` - Logs every time the shop is opened in the main menu; logs the players current coins

Key Scripts: `Roll-A-Ball\Assets\Scripts\AnalyticsManager.cs`, `Roll-A-Ball\Assets\Scripts\GameManager.cs`, `Roll-A-Ball\Assets\Scripts\ShopManager.cs`

### Cloud Code & Cloud Save
* Cloud code is the server-side logic whereas Cloud Save stores the player's data

* On sign-in, the game initialises the player's cloud economy, submits pending coin rewards, then refreshes the local coin and item counts from Cloud Save

* The game can use anonymous Unity Authentication, with Unity Player Accounts or Google Play Games linked to the player's account (Google Play Games is Android-specific)

* At the end of a run, earned coins are queued locally in PlayerPrefs with a unique reward ID which the server uses to avoid crediting the same reward twice, then the cloud balance is updated

* Purchases are also processed server-side: the server checks its product catalogue and the player's cloud balance before updating the balance and item counts

* A failed cloud sync leaves rewards queued locally for a later sign-in/initialisation

Key Scripts: `Roll-A-Ball\Assets\Scripts\LoginManager.cs`, `Roll-A-Ball\Assets\Scripts\PlayerDataManager.cs`, `Roll-A-Ball\Assets\Scripts\PlayerPrefsManager.cs`, `Roll-A-Ball\RollABallCloud\Project\PlayerDataService.cs`

## User Manual & Controls Guide

<!-- How to tilt the device to steer -->
* Hold the device comfortably and tilt it left, right, fowards or back to tilt the board in that direction

<!-- Explain how gyro calibration/recentring works -->
* If the gyro controls don't feel right, you can press the recalibrate button in the top left of the screen during gameplay
* If the gyro doesn't seem to connect at all, open the pause menu and press the `restart` button

<!-- What each hazard does -->
* There are moving laser gates that deal 1 heart of damage each collision
* When you lose a heart, you respawn and have 3s of immunity

## References

### Account Managing - Sign in's
* [Unity Gaming Services tutorial series Part 2: Player login](https://youtu.be/oqi9xsJZb5A?si=xViy6NRq4wkLsOl0)
* [Unity Gaming Services tutorial series Part 4: Google Play Games login](https://youtu.be/hsJsGuDtAD8?si=NwnfxC9KSu3c0gNX)

### Audio Managing
* [AudioSource clip](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/AudioSource-clip.html)