<p align="center">
  <img src="https://github.com/jqackkk/YSharp/blob/c89b4f0324788312586ca6e7b1476d71bf294ba7e7ed201a45aacd71f83a540e/LogoAssets/Logo%20%7C%20Pantone%202010.png?raw=true" alt="Y# (ysharp) Banner Logo" width="100%" />
</p>

<h1 align="center">Y# (ysharp)</h1>

<p align="center">
  <strong>A BASIC-inspired systems &amp; native cross-platform app language with a compiler written 100% in Forth.</strong>
</p>

<p align="center">
  <a href="https://github.com/jqackkk/YSharp">
    <img src="https://img.shields.io/badge/Compiler-Forth%20(gforth)-F75590?style=flat-square&logo=gnu&logoColor=white" alt="Compiler: Forth" />
  </a>
  <img src="https://img.shields.io/badge/Extensions-.ys%20%7C%20.ysm-2b2d42?style=flat-square" alt="Extensions: .ys | .ysm" />
  <img src="https://img.shields.io/badge/CLI-ARM64%20Native-0f172a?style=flat-square&logo=arm&logoColor=white" alt="CLI: ARM64 Native" />
  <img src="https://img.shields.io/badge/macOS-Swift%20%2F%20SwiftUI-000000?style=flat-square&logo=apple&logoColor=white" alt="macOS: Swift / SwiftUI" />
  <img src="https://img.shields.io/badge/Linux%20%26%20BSD-GTK4%20%2F%20Libadwaita-4A86CF?style=flat-square&logo=linux&logoColor=white" alt="Linux & BSD: GTK4" />
  <img src="https://img.shields.io/badge/Windows-C%23%20%2F%20WinUI%203-0078D6?style=flat-square&logo=windows&logoColor=white" alt="Windows: WinUI 3" />
  <img src="https://img.shields.io/github/last-commit/jqackkk/YSharp?style=flat-square&color=F75590" alt="Last Commit" />
  <img src="https://img.shields.io/github/repo-size/jqackkk/YSharp?style=flat-square&color=64748b" alt="Repo Size" />
</p>

---

Y# bridges clean, readable BASIC-style syntax with native performance. Write command-line tools and low-level systems code that compile straight to **native ARM64 machine code**, or build **native-feeling GUI applications** for **macOS**, **Linux**, **BSD**, and **Windows** from a unified three-file project structure.

---

## Highlights

- **Forth-Powered Compiler**: Built from scratch in ANS Forth / Gforth (`src/*.fs`) — **zero C in the compiler**.
- **Two File Extensions**:
  - **`.ys`** — Main Y# source files (and the 3 interconnected app files: `app.ys`, `backend.ys`, `styles.ys`).
  - **`.ysm`** — Reusable Y# modules (`IMPORT "module.ysm"`) and secondary app windows (`NEW.WINDOW WITH "portal.ysm"`).
- **Native CLI & Systems Binaries**: Compiles `.ys` + `.ysm` directly to ARM64 Mach-O assembly (`.s`), assembled and linked with `as` and `ld`.
- **Cross-Platform Native GUI Apps**: Converts a Y# app project into each OS's native UI stack:
  - **macOS** (`--target mac`) → **Swift / SwiftUI** (`NavigationSplitView`, `LazyVGrid`, `List`, `CommandMenu`, `NSSavePanel`, `NSPrintOperation`)
  - **Linux & BSD** (`--target linux` / `--target bsd`) → **GTK4 / Libadwaita (Vala)**
  - **Windows** (`--target windows`) → **C# / WinUI 3**

---

## Quick Start

### Prerequisites

| Platform | Required Tools |
| :--- | :--- |
| **All** | **Gforth** (`brew install gforth` on macOS) |
| **macOS** | Xcode Command Line Tools (`as`, `ld`, `swiftc`) |
| **Linux / BSD** *(optional)* | `valac`, `gtk4`, `libadwaita-1` |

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

<details>
<summary><strong>CLI Flags &amp; Compiler Options</strong></summary>

<br />

| Flag | Description |
| :--- | :--- |
| `-o <output>` | Specify output binary/source path (defaults to input name without `.ys`) |
| `--target <os>` | Target platform for GUI apps: `mac`, `linux`, `bsd`, or `windows` |
| `--code-only` | Generate target source (`.swift`, `.vala`, `.cs`) without invoking the host compiler |
| `--asm` | Keep intermediate `.s` assembly and `.o` object files (or `.swift` source) |

</details>

---

## Language Guide

> [!TIP]
> Y# keywords are case-insensitive (`PRINT` or `print`) and support three comment styles: `'` (BASIC), `//` (C-style), and `|` (App-style).

<details>
<summary><strong>Variables, Constants, I/O &amp; Modules (<code>.ysm</code>)</strong></summary>

<br />

```vb
' Comments: ', //, or |
CONST ADMIN_ID = 1234
STORE VALID AS INTEGER
STORE USERNAME AS STRING = "Guest"

PRINT "Welcome, ", USERNAME
INPUT "Enter your user ID: ", VALID
```

Modules (`.ysm`) define reusable `CONST`, `STORE`, `SUB`, and `FUNC` blocks that `.ys` files import:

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

</details>

<details>
<summary><strong>Control Flow &amp; <code>FOR CASE ... WHERE:</code> Dispatch Loop</strong></summary>

<br />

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

</details>

---

## Cross-Platform App Architecture

A Y# GUI application is organized into **three interconnected `.ys` files** that share symbols and call into each other seamlessly:

| File | Responsibility |
| :--- | :--- |
| **`styles.ys`** | UI guidelines: window size, accent hex, sidebar width, button dimensions, font sizes, closing behavior |
| **`backend.ys`** | Application state, live events, sign-ins, `SUB`/`FUNC` handlers, and `.ysm` imports |
| **`app.ys`** | Declarative UI layout: sidebars, titlebars, menubars, lists, grids, cards, and pane editors |

<details>
<summary><strong>App UI Example (Sidebar, Titlebar, Menubar, Cards &amp; Multi-Window)</strong></summary>

<br />

```vb
IMPORT "portal.ysm"

SET WINDOW SIZE AS 80x35
SET ACCENT AS F75590
SET CLOSING AS IMMEDIATE

FOR SIDEBAR WHERE:
    CASE "Files" AS LINK
        DISPLAY:
        TITLE "Files"
        DIVIDER
        LIST:
            PULL FROM /Users/jackdavenport/Downloads AND ALLOW OPENING
    CASE "Apps" AS LINK
        DISPLAY:
        TITLE "Apps"
        DIVIDER
        GRID:
            PULL FROM /Applications AND ALLOW OPENING
    END CASE
END FOR

FOR TITLEBAR WHERE:
    CASE "Info" AS BUTTON
        DISPLAY ONCLICK:
        CARD:
            PULL FROM /Users/jackdavenport/Downloads/ysharp.png AND ALIGN TOP
            HEADING "About Y#"
            BODY "Y# is a programming language for all."
    CASE "Print" AS BUTTON
        DISPLAY ONCLICK:
            SYSTEM.PRINT.DIALOG, CURRENTPANE
    CASE "Portal" AS BUTTON
        DISPLAY ONCLICK:
            NEW.WINDOW WITH "portal.ysm"
    END CASE
END FOR
```

</details>

<details>
<summary><strong>Live RSS Grids, Markdown Pane Editor, Font Picker &amp; Save As</strong></summary>

<br />

```vb
FOR SIDEBAR WHERE:
    CASE "News" AS LINK
        DISPLAY:
        TITLE "News"
        DIVIDER
        GRID:
            SET GRID AT 3 COLUMNS
            PULL FROM LINK "https://feeds.bbci.co.uk/news/world/rss.xml"
    CASE "TextEditor" AS LINK
        DISPLAY:
        TITLE "Text Editor"
        DIVIDER
        INPUT AS PANE:
            FORMAT AS MARKDOWN
            ALLOW TAKEOUT AS MARKDOWN, PDF, TXT
    END CASE
END FOR

FOR TITLEBAR WHERE:
    CASE "Font" AS BUTTON
        DISPLAY ONCLICK:
        FONT.PICKER.WINDOW:
            IF TEXT IS SELECTED THEN
                CHANGE FONT FOR SELECTED
            ELSE
                IGNORE
            END IF
    CASE "Export" AS BUTTON
        DISPLAY ONCLICK:
            SYSTEM.SAVEAS.DIALOG, CURRENTPANE
    END CASE
END FOR
```

</details>

---

## Low-Level Systems Programming

> [!NOTE]
> Y# compiles systems code directly to ARM64 instructions (`ldrb`/`strb`, `and`/`orr`/`eor`/`lsl`/`lsr`, `svc #0x80`, `bl`) with zero C runtime dependency beyond `libSystem`.

<details>
<summary><strong>Types, Pointers, Structs, Bitwise Ops, Syscalls &amp; Inline ASM</strong></summary>

<br />

```vb
ENUM SysStatus
    STATUS_OK = 0
    STATUS_ERR = 1
END ENUM

PACKED STRUCT PacketHeader
    MAGIC   AS UINT32
    VERSION AS UINT16
    FLAGS   AS UINT8
END STRUCT

EXTERN FUNC getpid() AS INT32 FROM "libSystem.B.dylib"

STORE HDR AS PacketHeader
HDR.MAGIC = 123456
HDR.VERSION = 2
HDR.FLAGS = 7

' Fixed-width buffers, pointers & manual memory
STORE BUF[16] AS BYTE
BUF[0] = 65
STORE HEAP AS RAWPTR = ALLOCATE(16)
ZEROMEM(HEAP, 16)
COPYMEM(HEAP, BUF, 2)
FREE(HEAP)

' Bitwise math & direct kernel syscall
STORE MASK AS UINT32 = (1 SHL 3) BITOR 1
STORE PID  AS INT64  = SYSCALL(20)

ASM:
    nop
END ASM
```

</details>

---

## Project Structure

<details>
<summary><strong>View Full Repository Tree</strong></summary>

<br />

```text
ysharp/
├── ysc                     # Compiler CLI launcher (gforth -m 16M)
├── src/
│   ├── ysc.fs              # Main Forth compiler driver & linker
│   ├── utils.fs            # String utilities, IMPORT resolution, error reporting
│   ├── lexer.fs            # Tokenizer (keywords, literals, comments, paths)
│   ├── symtab.fs           # Symbol tables, fixed-width types & struct registry
│   ├── codegen.fs          # ARM64 Mach-O assembly generator & runtime
│   ├── parser.fs           # Recursive-descent CLI & systems parser
│   ├── app_ir.fs           # 3-file GUI app & multi-window IR/parser
│   └── targets.fs          # Swift/SwiftUI, GTK4 Vala, and C#/WinUI 3 emitters
├── examples/
│   ├── portal.ys           # Interactive CLI portal example
│   ├── demo.ys             # Language feature demo
│   ├── users.ysm           # User validation module
│   ├── schedules.ysm       # Schedule module
│   └── app_demo/           # 3-file cross-platform GUI app demo
└── tests/
    ├── run_tests.sh        # Automated end-to-end test runner
    ├── suite.ys            # Core language test suite
    ├── sys_test.ys         # Low-level systems programming test suite
    └── math_mod.ysm        # Test module
```

</details>

---

## Running Tests

```sh
./tests/run_tests.sh
```

<p align="right">
  <a href="#y-ysharp">Back to Top</a>
</p>
