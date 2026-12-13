Kopi Master: Ya Kun AR Game (Readme for DDA)

An Android AR game where players scan receipt image targets, brew Ya Kun Kaya Toast's signature drinks, and build a drink collection saved to their account in Firebase.

1. Content displayed
The game uses Ya Kun Kaya Toast, a Singapore heritage brand, as its theme. The player points the phone at receipt image targets, the app tracks them in AR, and the player brews three signature drinks by following each recipe:

Kopi
1 kopi, 2 sugar, 2 condensed milk

Kopi C
1 kopi, 2 sugar, 1 condensed milk

Kopi O
1 kopi, 2 sugar

The game shows a recipe panel, a brewing HUD with progress, and success and fail screens. Each drink brewed is saved to the player's account and appears in the Collection screen as n/3 with a slot for each drink. Collecting all 3 drinks unlocks the reward panel.

2. What the application caters for
  • Singapore youths who may not know how to order coffee in Singapore or people who just wants to know the differences between Kopi O or Kopi C for example.
  • Players on Android phones, since the app is built for mobile AR with image tracking.
  • Both returning players who want progress saved to their account, and casual players who just want to try it as a guest.
  • Heritage awareness: players learn the real kopi order terms (Kopi, Kopi C, Kopi O) by making them, preserving the knowledge of these heritage.

3. Game flow and wireframes
  1.  Home screen: the player chooses Sign in, Register, or Continue as guest.
  2.  Register: email and password. A profile is created in Firebase. Errors show as friendly messages.
  3.  Sign in: email and password. A wrong password or email shows "Incorrect email or password."
  4.  Guest: goes straight to the game. Nothing is saved.
  5.  AR scene: the player scans a receipt image target and sees the drink recipe.
  6.  Brewing: the player follows the recipe. A success or fail screen follows.
  7.  Collection: shows the drinks collected so far (n/3). Signed-in players' drinks are loaded from Firebase and persist between sessions.
  8.  Reward: all 3 drinks collected unlocks the reward panel.
  figma link of low fidelity wireframes done up by Aerica: https://www.figma.com/design/67rAewtBHFUAmf9QzqFzJU/Untitled?node-id=0-1&t=7Qvus3hN7sViePQ2-1
  
4. Database design and Firebase features
The app uses Firebase Authentication (email and password) and the Firebase Realtime Database.

recipes/<drinkId>
Drink name and ingredient amounts, readable by everyone

users/<uid>/profile
username, email, createdAt

users/<uid>/collection/<drinkId>
collectedAt timestamp for each drink the player has brewed

  • Authentication issues handled: email already in use, invalid email, weak password, wrong password, no network, too many attempts and timeouts. Each shows a friendly message.
  • Fallbacks: database calls time out after 8 seconds with a clear message, a missing profile is recreated on sign-in, and guest mode lets the player play without an account.
  • Rules: [Describe the final published rules here: recipes readable by all, each user can only read and write their own users/<uid> data.]
  • A JSON export of the database with sample data is submitted as DDA_Asg1_<ProjectName>_Database.json.
  
5. External assets and libraries

Unity 6.3 LTS (6000.3.13f1)
Game engine
Unity Technologies

Firebase Unity SDK (Auth, Realtime Database)
Accounts and data storage
Google Firebase

TextMeshPro
UI text
Unity package

Ya Kun logo
Branding on the screens
Ya Kun Kaya Toast (used for this school project only)
[Add AR Foundation / ARCore, audio and any other packages or assets your partner used]

Audio Packs
Sound Effects for game mechanics
FreeSounds.com

Test account for markers: email [plswork@gmail.com], password [123456].
