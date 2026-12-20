# VBPGE CHIP-8 Emulator

A feature-rich CHIP-8 emulator built with `vbPixelGameEngine` in VB.NET, designed specifically for **Windows systems**, and is not compatible with other operating systems due to dependencies on Windows Multimedia API. This project brings the classic CHIP-8 virtual machine to life with modern graphics and audio capabilities.

> **Update on December 20, 2026**: Removed the legacy `vbPixelGameEngine.dll` dependency and replaced it with the latest `vbPixelGameEngine` library (also introduced a new 8x8 font).

![Emulator Screenshot](screenshot.png)

## ✨ Features

- **Full CHIP-8 Instruction Set**: Complete support for all 35 CHIP-8 instructions
- **High-Performance Emulation**: 720 cycles per second for smooth gameplay
- **Customizable Graphics**: Uses sprite-based rendering for pixel-perfect visuals
- **Built-in Keyboard Mapping**: Visual reference for CHIP-8 to keyboard mappings
- **ROM Management**: Easy loading and reloading of CHIP-8 cartridges
- **Authentic Sound**: Square wave audio generation via Windows Multimedia API
- **Precision Timers**: Accurate delay and sound timer implementation

## 🎮 Keyboard Mapping

The emulator uses a classic CHIP-8 keyboard layout mapped to your computer keyboard:

| CHIP-8 Key | Keyboard |
|------------|----------|
| 1          | 1        |
| 2          | 2        |
| 3          | 3        |
| C          | 4        |
| 4          | Q        |
| 5          | W        |
| 6          | E        |
| D          | R        |
| 7          | A        |
| 8          | S        |
| 9          | D        |
| E          | F        |
| A          | Z        |
| 0          | X        |
| B          | C        |
| F          | V        |

## 🎯 Controls

| Key | Action |
|-----|--------|
| **5** | Show/hide keyboard mapping reference |
| **6** | Reload current cartridge |
| **ESC** | Exit the emulator |

There is a known limitation on cartridge loading. See the section [Quick Start → Loading Cartridges](#loading-cartridges) for more details.

## 📋 Requirements

- **Windows 10** or later (64-bit)
- [.NET SDK 10](https://dotnet.microsoft.com/en-us/download) or later
- `vbPixelGameEngine` library, included in the project via NuGet package manager

## 🚀 Quick Start

### Installation

Clone this repository to your local machine:

```bash
git clone https://github.com/Pac-Dessert1436/VBPGE-Chip8-Emulator.git
cd VBPGE-Chip8-Emulator
```

### Running the Emulator

1. Open the solution in Visual Studio 2022 or later
2. Restore NuGet dependencies if not already done
3. Build the project (Ctrl+Shift+B) and run the emulator (F5)
4. When prompted, enter the name of a CHIP-8 cartridge (without the `.ch8` extension)

### Loading Cartridges

Place your CHIP-8 ROM files in the `cartridges` folder with the `.ch8` extension. When the emulator starts, simply enter the filename without the extension.

To load a different cartridge during the emulator's runtime, press 5 to access the keyboard mapping screen, then press 6 to return to the cartridge selection prompt.

> **Known Issue**: After selecting a new cartridge via the selection prompt, the display may flash. If this occurs, press **6** to reload the cartridge, which will resolve the issue.

## 📦 Included Cartridges

The following test cartridges and games are included:

### Test Programs
- `1-chip8-logo.ch8` - CHIP-8 logo demo
- `2-ibm-logo.ch8` - IBM logo demo
- `3-corax+.ch8` - Corax+ test suite
- `4-flags.ch8` - Flag test
- `5-quirks.ch8` - Quirks test
- `6-keypad.ch8` - Keypad test
- `7-beep.ch8` - Sound test
- `8-scrolling.ch8` - Scrolling test

### Games
- `airplane.ch8` - Airplane shooter
- `breakout.ch8` - Breakout clone
- `connect_4.ch8` - Connect Four
- `kaleidoscope.ch8` - Visual demo
- `lunar_lander.ch8` - Lunar Lander
- `one_player_pong.ch8` - Single-player Pong
- `reversi.ch8` - Reversi/Othello
- `soccer.ch8` - Soccer game
- `space_invaders.ch8` - Space Invaders clone
- `squash.ch8` - Squash game
- `submarine.ch8` - Submarine game
- `tetris.ch8` - Tetris clone

## 🛠️ Technical Details

| Specification | Value |
|---------------|-------|
| **Display Resolution** | 64x32 pixels (scaled to 24x24 per pixel) |
| **Clock Speed** | 720 Hz |
| **Frame Rate** | 60 FPS |
| **Memory** | 4KB RAM (0x000-0xFFF) |
| **Registers** | 16 general-purpose (V0-VF) |
| **Stack Depth** | 16 levels |
| **Timers** | 60 Hz (delay and sound) |

## 📁 Project Structure

```
VBPGE Chip8 Emulator/
├── cartridges/          # CHIP-8 ROM files
├── images/              # Sprite images (foreground/background)
├── Program.vb           # Main application entry point
├── Chip8Machine.vb      # CHIP-8 virtual machine core
├── SoundProcessor.vb    # Audio processing module
├── vbPixelGameEngine.dll # Graphics engine dependency
├── VBPGE Chip8 Emulator.vbproj
├── VBPGE Chip8 Emulator.slnx
├── LICENSE              # MIT License
├── LICENSE-ADDITIONAL   # Additional licensing info
└── README.md            # Project documentation
```

## 🔧 Development

### Architecture

The emulator follows a modular design:

- **Program.vb**: Handles the game loop, user input, and rendering
- **Chip8Machine.vb**: Implements the CHIP-8 CPU, memory, and instruction set
- **SoundProcessor.vb**: Manages audio output using Windows MM API

### Building from Source

1. Install [Visual Studio 2022](https://visualstudio.microsoft.com/)
2. Install .NET 10 SDK
3. Open `VBPGE Chip8 Emulator.slnx`
4. Build and run

## 📄 License

This project is licensed under the MIT License. See the [LICENSE](LICENSE) file for details.

Additional licensing information is available in [LICENSE-ADDITIONAL](LICENSE-ADDITIONAL).

## 🙏 Acknowledgments

- Inspired by [@DualBrain](https://github.com/DualBrain)'s CHIP-8 implementation
- Built with [vbPixelGameEngine](https://github.com/DualBrain/vbPixelGameEngine)
- Original CHIP-8 specification by Joseph Weisbecker

---

Enjoy your retro gaming experience! 🎮