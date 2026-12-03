# Y# (`ysharp`)

> A BASIC-inspired systems & native cross-platform app language with a compiler written **100% in Forth**.

Y# bridges clean, readable BASIC-style syntax with native performance. Write command-line tools that compile straight to **native ARM64 machine code**, or build **native-feeling GUI applications** for **macOS**, **Linux**, **BSD**, and **Windows** from a unified three-file project structure.

---

## ✨ Highlights

- **Forth-Powered Compiler**: Built from scratch in ANS Forth / Gforth (`src/*.fs`) — no C in the compiler.
- **Two File Extensions, Clear Roles**:
  - **`.ys`** — Main Y# source files (and the 3 interconnected app files: `app.ys`, `backend.ys`, `styles.ys`).
  - **`.ysm`** — Reusable Y# modules (`IMPORT "module.ysm"`) that `.ys` files pull functions, subroutines, and constants from.
- **Native CLI Binaries**: Compiles `.ys` + `.ysm` directly to ARM64 Mach-O assembly (`.s`), assembled and linked with `as` and `ld`.
- **Cross-Platform Native GUI Apps**: Converts a 3-file Y# app project into each OS's native UI stack:
  - **macOS** (`--target mac`) → **Swift / SwiftUI** (`NavigationSplitView`, `LazyVGrid`, `List`)
  - **Linux & BSD** (`--target linux` / `--target bsd`) → **GTK4 / Libadwaita (Vala)**
  - **Windows** (`--target windows`) → **C# / WinUI 3**

---

## 🚀 Quick Start

### Prerequisites

- **Gforth** (`brew install gforth` on macOS)
- **macOS**: Xcode Command Line Tools (`as`, `ld`, `swiftc`)
- **Linux / BSD** *(optional, for compiling GUI apps locally)*: `valac`, `gtk4`, `libadwaita-1`

### Build & Run a CLI Program

```sh
./ysc examples/portal.ys
./examples/portal
```

### Build & Run a Native GUI App

Pass either `app.ys` or the directory containing `styles.ys`, `backend.ys`, and `app.ys`:

```sh
# Compile & run natively on macOS (SwiftUI)
./ysc examples/app_demo --target mac -o examples/app_demo/app_mac
./examples/app_demo/app_mac
```

Emit native source code for other platforms:

```sh
./ysc examples/app_demo --target linux --code-only -o app_linux
./ysc examples/app_demo --target bsd --code-only -o app_bsd
./ysc examples/app_demo --target windows --code-only -o app_win
```

### CLI Options

| Flag | Description |
| :--- | :--- |
| `-o <output>` | Specify output binary/source path (defaults to input name without `.ys`) |
| `--target <os>` | Target platform for GUI apps: `mac`, `linux`, `bsd`, or `windows` |
| `--code-only` | Generate target source (`.swift`, `.vala`, `.cs`) without invoking the host compiler |
| `--asm` | Keep intermediate `.s` assembly and `.o` object files (or `.swift` source) |

---

## 📖 Language Guide

### Comments, Variables & Constants

```vb
' Single-line comment (BASIC style)
// C-style comment
| Pipe comment (App style)

CONST ADMIN_ID = 1234
STORE VALID AS INTEGER
STORE USERNAME AS STRING = "Guest"
```

### Input & Output

```vb
PRINT "Welcome, ", USERNAME
INPUT "Enter your user ID: ", VALID
```

### Modules (`.ysm`)

Modules define reusable `CONST`, `STORE`, `SUB`, and `FUNC` blocks that `.ys` files import:

```vb
' users.ysm
CONST ADMIN_ID = 1234

FUNC IS_VALID_USER(uid AS INTEGER) AS INTEGER
    IF uid = ADMIN_ID THEN
        RETURN 1
    END IF
    RETURN 0
END FUNC
```

```vb
' main.ys
IMPORT "users.ysm"

IF IS_VALID_USER(1234) = 1 THEN
    PRINT "Access granted!"
END IF
```

### Control Flow

Y# supports `IF / ELSEIF / ELSE / END IF`, `SELECT CASE ... END SELECT`, `FOR ... TO ... STEP ... NEXT`, `DO ... LOOP UNTIL/WHILE`, `WHILE ... END WHILE`, `EXIT`, and the signature `FOR CASE ... WHERE:` dispatch loop:

```vb
FOR CASE 1-3 WHERE:
    INPUT "Select option (1-3): ", VALID
    CASE 1
        PRINT "Option 1 selected"
    CASE 2
        PRINT "Option 2 selected"
    CASE 3
        PRINT "Goodbye!"
    CASE ELSE
        PRINT "Invalid option: ", VALID
LOOP UNTIL VALID = 3
```

---

## 🖥️ Cross-Platform App Architecture

A Y# GUI application is organized into **three interconnected `.ys` files** that share symbols and call into each other seamlessly:

| File | Responsibility |
| :--- | :--- |
| **`styles.ys`** | UI guidelines: window size, sidebar width, button dimensions, font sizes, corner radius |
| **`backend.ys`** | Application state, live events, sign-ins, `SUB`/`FUNC` handlers, and `.ysm` imports |
| **`app.ys`** | Declarative UI layout: sidebars, viewpanes, lists, grids, buttons, and inputs |

### Example App (`ExampleCode/app.ys`)

```vb
SET WINDOW SIZE AS 80x35

FOR SIDEBAR WHERE:
    CASE "Files" AS LINK
        DISPLAY:
        TITLE "Files"
        DIVIDER
        SEGMENTED_LIST:
            PULL FROM /Users/jackdavenport/Downloads
    CASE "Apps" AS LINK
        DISPLAY:
        TITLE "Apps"
        DIVIDER
        GRID:
            PULL FROM /Applications
```

---

## 📁 Project Structure

```text
ysharp/
├── ysc                     # Compiler CLI launcher (gforth -m 16M)
├── src/
│   ├── ysc.fs              # Main Forth compiler driver & linker
│   ├── utils.fs            # String utilities, IMPORT resolution, error reporting
│   ├── lexer.fs            # Tokenizer (keywords, literals, comments, paths)
│   ├── symtab.fs           # Symbol tables & string literal pool
│   ├── codegen.fs          # ARM64 Mach-O assembly generator & runtime
│   ├── parser.fs           # Recursive-descent CLI parser & compiler
│   ├── app_ir.fs           # 3-file GUI app IR & parser
│   └── targets.fs          # Swift/SwiftUI, GTK4 Vala, and C#/WinUI 3 emitters
├── examples/
│   ├── portal.ys           # Interactive CLI portal example
│   ├── demo.ys             # Language feature demo
│   ├── users.ysm           # User validation module
│   ├── schedules.ysm       # Schedule module
│   └── app_demo/           # 3-file cross-platform GUI app demo
├── ExampleCode/
│   ├── app.ys              # Sidebar + Segmented List + Grid reference app
│   └── portal.ys           # Portal reference syntax
└── tests/
    ├── run_tests.sh        # Automated end-to-end test runner
    ├── suite.ys            # Core language test suite
    └── math_mod.ysm        # Test module
```

---

## 🧪 Running Tests

```sh
./tests/run_tests.sh
```
