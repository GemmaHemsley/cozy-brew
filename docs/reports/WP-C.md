# WP-C report: café world views

## Summary
Reusable, rules-free views: CafeRoom, Barista, Biscuit, Customer, OrderTicket, DialogueBox, plus a RoomPreview dev scene. Scenes are one root node + script; children are built in code (guarded by `EnsureBuilt()` so API calls work before `_Ready`).

## Files added
- scripts/cafe/view/: CafeRoom.cs, Barista.cs, Biscuit.cs, Customer.cs, OrderTicket.cs, DialogueBox.cs, BlinkTimer.cs (Godot-free helper), RoomPreview.cs (dev)
- scenes/actors/: CafeRoom.tscn, Barista.tscn, Biscuit.tscn, Customer.tscn; scenes/ui/: OrderTicket.tscn, DialogueBox.tscn; scenes/dev/RoomPreview.tscn
- scripts/dev/WorldSmoke.cs

## Node trees
- CafeRoom (Node2D, YSortEnabled): Background (Node2D, ZIndex -1: wallpaper/wainscot/floor tile Sprite2Ds, 2 windows, chalkboard, shelf, 3 lamps) · Counter (Node2D at y=100: counter top + front tiles x 64..320, espresso machine) · table/chair/chair/plant/plant holders (Node2D at feet, each with one Sprite2D). Layout: wall 0-63, floor 64+, counter y 68-100, slots y=118 at x 96/160/224, barista (120,80), door (-16,118). Nothing but the room is placed below y=118 so the dialogue box area is free.
- Barista / Biscuit (Node2D, origin = feet): one Sprite2D. Barista toggles idle/bob every 0.25 s, blink 0.12 s every 3-5 s.
- Customer (Node2D, origin = feet): Sprite2D, ProgressBar (PatienceBar variation, 16x4, 6 px above head), Label name (hidden unless `ShowName(true)`).
- OrderTicket (Control): PanelContainer > VBox [HBox(ORDER #nn Secondary label, name Heading label), HBox(TextureRect 16x16 icon, item Label), ProgressBar (Apricot default fill)].
- DialogueBox (Control): PanelContainer at (8,118) size 304x57 > VBox [HBox(name Heading, "Patience" Secondary, PatienceBar 40x4), line Label (word wrap), HBox right-aligned(Button "Start brewing", Button "Chat")]. Starts hidden.
- RoomPreview: Room with Barista, Biscuit (on counter, 280,101), Customer0-2 in slots as children of the room (so they y-sort), CanvasLayer with OrderTicket and DialogueBox, filled by RoomPreview.cs.

## How verified
- `dotnet build`: 0 warnings, 0 errors. `dotnet test`: 14 passed.
- `"$GODOT" --headless --path . res://scenes/dev/SmokeTest.tscn`: `SMOKE OK (33 checks)`, 21 of them in the World suite.
- No visual check was done (no screenshots); layout numbers should be eyeballed in the editor via RoomPreview.tscn.

## Deviations
- Smoke suites are synchronous, so awaiting frames is impossible; WorldSmoke pauses the customer's tween and calls `Tween.CustomStep`. This needs `Customer.ActiveTween` (public getter, test hook).
- OrderTicket is ~86 px wide (content min width), not exactly 80; the 80 is a minimum.
- DialogueBox `Hide()` uses `new` to hide `CanvasItem.Hide()`; `Show(string,string)` is an overload.
- Extra public members beyond the contract: `Customer.ShowName`, `OrderTicket.ItemName/CustomerName`, `DialogueBox.NameText/LineText/BrewEnabled/ChatEnabled`.
- Cancel (X) has no meaning in these views, so it is unhandled. Z is handled in DialogueBox `_Input` for the focused button (Enter works through ui_accept).

## Needs from other packages
- Screens (WP-B/E) must add the DialogueBox/OrderTicket to a CanvasLayer or a Control root (DialogueBox positions itself at (8,118) in its parent's coordinates) and add actors as children of CafeRoom so they y-sort.
- Customer art mapping to regulars still unconfirmed (manifest).

## Open questions
- Is the order chip on the counter (design reference ~(163,87)) a separate small view? Not built; OrderTicket covers the ticket.

## Ideas for later
- Door sprite/bell, seated customer poses, walk cycle, cat wandering, name tags on hover.
