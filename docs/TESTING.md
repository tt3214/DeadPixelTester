# Dead Pixel Tester: testing record

Only results that were actually observed are recorded here.

## Environment
Windows 11 Home 26H2 (build 26300), one 1920 × 1080 monitor at 100% scaling, 2026-12-28.

## Automated tests
`dotnet run -c Release -- --live`: 16 passed, 0 failed (14 unit, 2 live).
Screen order and wrap-around, viewed count, key mapping, hint fade, flasher colours, monitor text and layout,
painted pixels for solid, checkerboard and gradient screens; live monitor list and exact window placement
(window never shown).

## Real app checks (release exe)
- Window stayed responsive (60/60 polls over 6 s) and used no CPU when idle.
- Start test (button message to the app's own window) opened a test window covering 0,0 to 1920,1080; it closed on
  a close message and the app exited normally.
- Light and dark screenshots from sample data.

## Not tested
- [ ] Looking through the colours by hand: clicks, Space, arrows, Esc, H, auto-cycle, hint fade, hidden pointer
      (logic is unit tested; no input was simulated).
- [ ] The flasher window on screen: flashing, dragging, nudging, closing.
- [ ] Two or more monitors, mixed scaling, rotated screens, unplugging a monitor during a test.
- [ ] HDR, remote desktop, Windows 10, high DPI for the main window.
