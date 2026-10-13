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
- Add zoom in/out to previewer DONE
- Add character position options in the previewer DONE
- Make previewer on the side and square, make buttons to switch between menus
- Make power block button also a filter to display it on top of the playlist
- Add pin in playlist to pin lanes to top of playlist (lanes that user are using often)
- 
