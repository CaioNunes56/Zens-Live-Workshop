# UI

- Improve sprites
- Improve UX:
 - Add drag and drop of weapon sprites if possible
 - Improve UI icons and overall look
 - Fix some of the buttons sizes (hitboxes are shifted sometimes)

# Features

- Add more effects (action blocks)
- Improve generated code's readability and efficiency
- Improve physics by alot to make it intuitive and add an option to be mirrored when depending on the players direction (so that it ehaves the same both ways when using rigid body physics)


# Bugs

- Fix bug where custom UI doesn't work unless you unfocus the the game and refocus it affects school computers
- Fix double registration of action blocks: ActionBlock calls ActionBlockLoader.Register from both Register() and SetupContent(), so every block is registered twice (IDs doubled)
- Fix bug where the speed of the projectile is determined by the swords shootSpeed (not a bug but needs to be adressed)


# Design 

- Add timer based code as seen in game dev class
- Make power block button also a filter to display it on top of the playlist
- Add pin in playlist to pin lanes to top of playlist (lanes that user are using often)

# NEW

- Add sounds
- Add checkmark UI box
- Use UI checkbox to create new configurations in 


#### Blocks
- Magnet to suck all projectiles onto target
- Delay block 




#### Extra settings
- Add setting to enable/disable/customize collision


Add a repeater class which will be a special setting on every block (found in each blocks settings). This should allow the user to set how many times a block repeats itself, kind of like like a loop 


On top of where the lanes are, add a panel that will have all the active collision blocks since they dont require a timeline lane. An active block will have its icon button be on the panel so that you can customize it or remove it the same way the sliders can be removed in the timeline lanes, so right click for delete and left click for change the settings. 


### EXTRA BLOCKS

- add sticky block -> lets blocks stick and not die on collision
- Area block -> allow user to configure a sprite and an effect over an area
- Effect block -> allows to change entity property with options

- Recall -> Brings back projectile to player (ex boomerang) settings allow to change speed and any curves when returning
- Homing 
- Teleport and blink forward
- Set gravity on or off
- Orbit a point or the owner
- Home toward cursor

- on tile hit vs on ennemy hit

- Apply buff or debuff (type, duration)
- Heal owner or target
- Knockback override
- Pull enemies in or push them away

- Change something overtime (tween block to automate any sliders)

- Implement if condition option on on hit block
- screen shake over a certain area from the player
- Particle spawner with continous spawning with x interval or single spawn mode


