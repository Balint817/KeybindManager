# KeybindManager

Keybinds for Muse Dash mods, read from config strings and from the game's own key settings.

```csharp
var entry = category.CreateEntry("Reset", "R");
var bind = new KeybindListener(entry);
bind.OnPress += l => DoReset();
// or
if (bind.IsHeld) { ... }
```

A keybind string is a list of key names separated by spaces. A leading `$` means the keys have to be pressed in that order. Besides normal `KeyCode` names there are special keys: `AnyInput`, `AnyKeyboard`, `AnyMouse`, `AnyController`, `AnyNoMouse` and the game's own bindings `Air1`, `Ground1`, `Fever` and their `...Bound` variants. `MDKeybinds` holds the listeners for the game's bindings.

Key states are worked out lazily, once per frame, the first time something asks for them. A listener that nobody reads costs nothing.

Listeners created from a string, entry or key list own their parser and release it in `Dispose()`.
