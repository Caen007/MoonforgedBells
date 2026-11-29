# Moonforged Bells

**Moonforged Bells** adds a collection of handcrafted, animated and interactive bells to Valheim.

## v.1.0.0

### Church Bells - 2 m, 4 m and 6 m

![Church Bells - 2 m, 4 m and 6 m](https://raw.githubusercontent.com/Caen007/MoonforgedBells/main/img/All3Bells.png)

### Door Bell

![Door Bell](https://raw.githubusercontent.com/Caen007/MoonforgedBells/main/img/DoorBell.png)

### Great Bell

![Great Bell](https://raw.githubusercontent.com/Caen007/MoonforgedBells/main/img/GreatBell.png)

Bring your villages, castles, churches and settlements to life with beautiful bell sounds and animations. Ring your bells manually, welcome approaching Vikings automatically, or create your own bell tower with a synchronized collection of church bells.

---

## What You Get

- Three Church Bells - 2 m, 4 m and 6 m
- Door Bell
- Great Bell
- Interactive Bell Controller
- Individual bell sounds and synchronized animations
- Automatic rope length adjustment for church bells
- Automatic player detection and repeating chimes
- Configurable crafting recipes and hammer categories

---


---

## Church Bells

The three Church Bells can be placed in towers, churches or anywhere in your settlement.

- **2 m Church Bell**
- **4 m Church Bell**
- **6 m Church Bell**

Press **E** to pull the rope and ring the bell three times.

The ropes automatically adjust their length towards the surface below, allowing you to build taller bell towers without having to reach the bell itself.

---

## Door Bell

Give your house or castle entrance its own interactive Door Bell. Press **E** to ring it.

---

## Great Bell

A large, animated bell for your temples, castles and settlements. Press **E** to strike the bell.

---

## Bell Controller

The Bell Controller allows you to operate nearby Church Bells without manually pulling their ropes.

- Automatically connects to Church Bells within 15 m by default.
- Hides the ropes of connected Church Bells.
- Rings connected bells in order of size, from smallest to largest, with a 1.5-second delay between bells.
- Automatically plays a chime sequence when a player enters the detection range, which is 25 m by default.
- Press **E** on the controller to start or stop repeating chimes.
- The controller button lights up while repeating chimes are active.
- Multiple nearby controllers can optionally be linked together to operate a shared group of bells.
- Removing the controller restores manual rope operation when no other controller is in range.

The Door Bell and Great Bell are operated independently and do not connect to the Bell Controller.

---

## Building Requirements

All pieces require a **Forge** by default.

| Piece | Default Recipe |
| --- | --- |
| 2 m Church Bell | 10 Silver, 5 Iron |
| 4 m Church Bell | 10 Iron, 5 Copper |
| 6 m Church Bell | 15 Bronze, 10 Tin |
| Door Bell | 2 Tin |
| Great Bell | 10 Core Wood, 20 Copper, 10 Wood |
| Bell Controller | 2 Bronze, 1 Wood |

---

## Config Options

Configuration file: `BepInEx/config/Moonforged.Bells.cfg`

- **Custom Hammer Tab:** Move Moonforged Bells into any build menu category you prefer.
  - Default is a custom **Moonforged Bells** tab.
  - Changeable with `CustomHammerTab` under `[Categories]`.
- **Piece Visibility:** Enable or disable individual pieces in the Hammer menu under `[Pieces]`. Existing placed pieces stay registered.
- **Individual Hammer Tabs:** Override the hammer category of each piece under `[Bell Hammer Tabs]`.
- **Custom Recipes:** Change the material requirements of each piece under `[Bell Recipes]`.
  - Example: `Iron:10, Copper:5`

### Bell Controller Settings

| Setting | Default | Description |
| --- | --- | --- |
| PlayerDetection | true | Ring connected Church Bells when a player enters the detection range. |
| LinkNearbyControllers | false | Allow nearby controllers to operate a shared group of bells. |
| LinkRange | 15 m | Maximum distance between a bell and a controller (1-50 m). |
| PlayerDetectionRange | 25 m | Player detection radius (1-150 m). |
| ControllerLinkRange | 15 m | Maximum distance between linked controllers (1-150 m). Defaults to LinkRange. |

These settings can be found under `[Controller]`.

Restart Valheim after changing the configuration to apply your settings.

---

## How to Install

1. **Install these first:**
   - [BepInEx Pack](https://valheim.thunderstore.io/package/denikson/BepInExPack_Valheim/)
   - [Jotunn](https://valheim.thunderstore.io/package/ValheimModding/Jotunn/)

2. **Add this mod:**
   - Download the `.dll`
   - Put it in:
     `BepInEx/plugins/MoonforgedBells/`

3. **Launch Valheim:**
   - Your new bells will appear in the Hammer menu.

   ----
   
## 🔔 More Bells to Come

This is only the beginning of **Moonforged Bells**! The collection will continue to expand with new handcrafted bells, chimes, unique sounds and seasonal designs.

### 🎄 Christmas Collection

- Christmas Bell
- Christmas Chimes
- Small Decorative Christmas Bells

### 🎃 Halloween Collection

- Halloween Bells
- Spooky Halloween Chimes

### Future Additions

- Viking-themed bells
- Decorative wind chimes
- Medieval bells
- More unique bell designs and sounds

These are planned additions for future updates.

Have an idea or a special bell you would like to see in Valheim? Feel free to share your suggestions on [Discord](https://discord.gg/ReGuuAtTn6).

Stay tuned — there are many more bells to come!

---

# 📝 Credits & Feedback

- Made by **Caenos**
- Inspired by the original **Bells** mod created by **bid**. Special thanks for the inspiration behind this project.
- GitHub: [Moonforged Bells](https://github.com/Caen007/MoonforgedBells)
- Join the community on [Discord](https://discord.gg/ReGuuAtTn6) for feedback, support, and sneak peeks.
- If the invite link expires, you can also find me in the Thunderstore or Valheim Discord communities.
- Watch live on **Twitch**: [https://www.twitch.tv/Caen007](https://www.twitch.tv/Caen007)
- Videos and tutorials on **YouTube**: [https://www.youtube.com/@Caenos007](https://www.youtube.com/@Caenos007)
- Join the discussion on **Reddit**: [Modded Valheim Discussion](https://www.reddit.com/r/ModdedValheim/comments/1vw3n30/comment/p5dtktq/?screen_view_count=2&ext-referrer=DIRECT)

## - Buy me a coffee: 💖 [PayPal](https://www.paypal.com/paypalme/Caenos)

### Special Thanks

- **bid** - for the original Bells mod and the inspiration
- **All my fans** - for the support, messages, and feedback

---

Happy building!