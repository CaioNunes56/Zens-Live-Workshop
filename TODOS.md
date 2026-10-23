# UI

- Improve sprites
- Improve UX:
 - Add drag and drop of weapon sprites if possible
 - Improve UI icons and overall look
 - Fix some of the buttons sizes (hitboxes are shifted sometimes)

# Features

- Add more effects (action blocks)
- Improve generated code's readability and efficiency
- Add sprite sheet processing (cutting and animating it)

# Bugs

- Fix bug where custom UI doesn't work unless you unfocus the the game and refocus it
- Fix double registration of action blocks: ActionBlock calls ActionBlockLoader.Register from both Register() and SetupContent(), so every block is registered twice (IDs doubled)

# Design 

- Add timer based code as seen in game dev class
- Make power block button also a filter to display it on top of the playlist
- Add pin in playlist to pin lanes to top of playlist (lanes that user are using often)

# NEW

- Add sounds
- Add checkmark UI box
- Use UI checkbox to create new configurations in 


#### Blocks
- Bounce block
- Homing 
- Magnet to suck all projectiles onto target
- Delay block 
- Area block -> allow user to configure a sprite and an effect over an area
- Effect block -> allows to change entity property with options
- Recall -> Brings back projectile to player (ex boomerang) settings allow to change speed and any curves when returning



#### Extra settings
- Add setting to enable/disable/customize collision


Add a repeater class which will be a special setting on every block (found in each blocks settings). This should allow the user to set how many times a block repeats itself, kind of like like a loop 


On top of where the lanes are, add a panel that will have all the active collision blocks since they dont require a timeline lane. An active block will have its icon button be on the panel so that you can customize it or remove it the same way the sliders can be removed in the timeline lanes, so right click for delete and left click for change the settings. 