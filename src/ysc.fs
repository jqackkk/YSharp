\ Y# (ysharp) Compiler Main Driver
\ Written in ANS Forth / Gforth

require ./utils.fs
require ./lexer.fs
require ./symtab.fs
require ./codegen.fs
require ./parser.fs
require ./app_ir.fs
require ./targets.fs

0 value in-path-a
0 value in-path-u
0 value out-path-a
0 value out-path-u
false value keep-asm?
false value code-only?
false value explicit-target?

: strip-ys-ext { addr u -- a2 u2 }
  u 3 > if
    addr u + 3 - 3 s" .ys" str-eq-ci? if
      addr u 3 - exit
    then
  then
  addr u ;

: ends-with-ci? { addr u suf su -- flag }
  u su < if false exit then
  addr u + su - su suf su str-eq-ci? ;

: print-usage ( -- )
  ." Y# (ysharp) Compiler - Written in Forth" cr
  ." Usage: ysc <file.ys | app_dir> [-o <output>] [--asm] [--target mac|linux|bsd|windows] [--code-only]" cr ;

: parse-target-name { a u -- }
  true to explicit-target?
  a u s" mac"     str-eq-ci? if TARGET-MAC     to app-target exit then
  a u s" macos"   str-eq-ci? if TARGET-MAC     to app-target exit then
  a u s" linux"   str-eq-ci? if TARGET-LINUX   to app-target exit then
  a u s" bsd"     str-eq-ci? if TARGET-BSD     to app-target exit then
  a u s" windows" str-eq-ci? if TARGET-WINDOWS to app-target exit then
  a u s" win"     str-eq-ci? if TARGET-WINDOWS to app-target exit then
  ." Error: Unknown target: " a u type cr 1 (bye) ;

: handle-cli-arg { a u -- }
  a u s" -o" str-eq? if
    argc @ 1 <= if ." Error: -o requires an output path" cr 1 (bye) then
    next-arg to out-path-u to out-path-a
    exit
  then
  a u s" --target" str-eq? if
    argc @ 1 <= if ." Error: --target requires a target name" cr 1 (bye) then
    next-arg parse-target-name
    exit
  then
  a u s" --asm" str-eq? if
    true to keep-asm?
    exit
  then
  a u s" --code-only" str-eq? if
    true to code-only?
    exit
  then
  a u s" -h" str-eq? a u s" --help" str-eq? or if
    print-usage 0 (bye)
  then
  in-path-u 0= if
    a u to in-path-u to in-path-a
  else
    ." Error: Unexpected argument: " a u type cr 1 (bye)
  then ;

: parse-cli-args ( -- )
  begin
    argc @ 1 >
  while
    next-arg handle-cli-arg
  repeat
  in-path-u 0= if print-usage 1 (bye) then
  \ If in-path is a directory containing app.ys, use <dir>/app.ys
  in-path-a in-path-u s" /app.ys" s+ { dir-app-a dir-app-u }
  dir-app-a dir-app-u file-exists? if
    dir-app-a to in-path-a
    dir-app-u to in-path-u
  then
  out-path-u 0= if
    in-path-a in-path-u strip-ys-ext to out-path-u to out-path-a
  then ;

: run-shell-cmd { addr u -- }
  addr u system
  $? 0<> if
    ." Error: Command failed: " addr u type cr
    1 (bye)
  then ;

: target-src-ext ( -- a u )
  app-target TARGET-MAC = if s" .swift" exit then
  app-target TARGET-WINDOWS = if s" .cs" exit then
  s" .vala" ;

: is-app-mode? ( -- flag )
  explicit-target? if true exit then
  in-path-a in-path-u s" app.ys" ends-with-ci? if true exit then
  in-path-a in-path-u path-dirname { dir-a dir-u }
  dir-a dir-u s" backend.ys" s+ file-exists?
  dir-a dir-u s" styles.ys" s+ file-exists? or ;

: compile-ysharp-app ( -- )
  in-path-a in-path-u file-exists? 0= if
    ." Error: File not found: " in-path-a in-path-u type cr 1 (bye)
  then

  in-path-a in-path-u path-dirname { dir-a dir-u }
  dir-a dir-u s" styles.ys"  s+ { sty-a sty-u }
  dir-a dir-u s" backend.ys" s+ { bk-a  bk-u  }

  sty-a sty-u file-exists? if
    sty-a sty-u mark-imported
    sty-a sty-u parse-app-file
  then
  bk-a bk-u file-exists? if
    bk-a bk-u mark-imported
    bk-a bk-u parse-app-file
  then
  in-path-a in-path-u already-imported? 0= if
    in-path-a in-path-u mark-imported
    in-path-a in-path-u parse-app-file
  then

  out-path-a out-path-u target-src-ext s+ { src-a src-u }
  src-a src-u open-out-file
  emit-target-app
  close-out-file

  code-only? if exit then

  app-target TARGET-MAC = if
    s\" swiftc -O -parse-as-library \"" src-a src-u s+ s\" \" -o \"" s+ out-path-a out-path-u s+ s\" \"" s+
    run-shell-cmd
    keep-asm? 0= if
      s\" rm -f \"" src-a src-u s+ s\" \"" s+ system
    then
  else app-target TARGET-LINUX = app-target TARGET-BSD = or if
    s\" valac --pkg gtk4 --pkg libadwaita-1 \"" src-a src-u s+ s\" \" -o \"" s+ out-path-a out-path-u s+ s\" \"" s+
    run-shell-cmd
  else
    ." Generated C# WinUI 3 source: " src-a src-u type cr
  then then ;

: compile-ysharp-cli ( -- )
  in-path-a in-path-u file-exists? 0= if
    ." Error: File not found: " in-path-a in-path-u type cr
    1 (bye)
  then

  out-path-a out-path-u s" .s" s+ { asm-a asm-u }
  out-path-a out-path-u s" .o" s+ { obj-a obj-u }

  asm-a asm-u open-out-file
  emit-asm-header
  emit-runtime-helpers
  emit-main-start

  in-path-a in-path-u mark-imported
  in-path-a in-path-u load-source-file
  next-token
  begin
    skip-newlines
    TOK-EOF tok-is? 0=
  while
    parse-stmt
  repeat

  emit-main-end
  emit-string-pool
  emit-globals-bss
  close-out-file

  \ Assemble with Apple as
  s\" as -arch arm64 \"" asm-a asm-u s+ s\" \" -o \"" s+ obj-a obj-u s+ s\" \"" s+
  run-shell-cmd

  \ Link with Apple ld against libSystem
  s\" ld -arch arm64 -o \"" out-path-a out-path-u s+
  s\" \" \"" s+ obj-a obj-u s+
  s\" \" -lSystem -syslibroot \"$(xcrun -sdk macosx --show-sdk-path)\" -e _main" s+
  run-shell-cmd

  keep-asm? 0= if
    s\" rm -f \"" asm-a asm-u s+ s\" \" \"" s+ obj-a obj-u s+ s\" \"" s+
    system
  then ;

: main ( -- )
  parse-cli-args
  is-app-mode? if compile-ysharp-app else compile-ysharp-cli then ;

main
bye
