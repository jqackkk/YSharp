\ Y# Compiler - Recursive-Descent Parser & Compiler
\ Written in ANS Forth / Gforth

\ ============================================================================
\ Forward Declarations & Loop / Switch Context
\ ============================================================================

defer parse-stmt
defer parse-expr
defer compile-imported-file

16 constant max-loop-depth
create loop-exit-lbls max-loop-depth cells allot
0 value loop-depth

: push-loop-exit ( lbl -- )
  loop-depth max-loop-depth >= if s" Loop nesting too deep" ys-error then
  loop-exit-lbls loop-depth cells + !
  loop-depth 1+ to loop-depth ;

: pop-loop-exit ( -- )
  loop-depth 1- to loop-depth ;

: current-loop-exit ( -- lbl )
  loop-depth 0= if s" EXIT outside of loop" ys-error then
  loop-exit-lbls loop-depth 1- cells + @ ;

\ Last variable used in INPUT or STORE (used as default dispatch var for FOR CASE 1-3 WHERE:)
-1 value last-var-is-local
-1 value last-var-idx

: record-last-var { is-loc idx -- }
  is-loc to last-var-is-local
  idx to last-var-idx ;

\ ============================================================================
\ Helpers for Variable Lookup & Type Parsing
\ ============================================================================

: parse-type-name ( -- ty )
  s" INTEGER" tok-kw? if next-token TY-INT exit then
  s" INT"     tok-kw? if next-token TY-INT exit then
  s" STRING"  tok-kw? if next-token TY-STR exit then
  s" STR"     tok-kw? if next-token TY-STR exit then
  s" Expected type (INTEGER or STRING)" ys-error ;

: lookup-var { addr u -- is-local idx ty kind }
  addr u find-local dup -1 <> if
    { lidx }
    true lidx l-type lidx cells + @ SYM-VAR exit
  then drop
  addr u find-global dup -1 <> if
    { gidx }
    false gidx g-type gidx cells + @ g-kind gidx cells + @ exit
  then drop
  s" Undefined variable: " addr u s+ ys-error ;

: cg-load-var { is-loc idx -- }
  is-loc if idx cg-load-local else idx cg-load-global then ;

: cg-store-var { is-loc idx -- }
  is-loc if idx cg-store-local else idx cg-store-global then ;

\ ============================================================================
\ Procedure Call Helper
\ ============================================================================

: emit-proc-call { pidx -- ret-ty }
  p-param-cnt pidx cells + @ { expected }
  0 { argc }
  TOK-RPAREN tok-is? 0= if
    begin
      parse-expr drop
      cg-push-x0
      argc 1+ to argc
      TOK-COMMA tok-is?
    while
      next-token
    repeat
  then
  TOK-RPAREN s" ')'" expect-tok
  argc expected <> if s" Wrong number of arguments in call" ys-error then
  \ Pop arguments into x0..x(argc-1) in reverse order
  argc 0 ?do
    argc 1- i - { reg }
    s"     ldr x" emit-str reg emit-num s" , [sp], #16" emit-line
  loop
  s"     bl _ys_fn_" emit-str pidx emit-num emit-nl
  p-ret-type pidx cells + @ ;

\ ============================================================================
\ Expression Parser (Result in x0, Type on Forth stack)
\ ============================================================================

: parse-primary ( -- ty )
  TOK-INT tok-is? if
    tok-num cg-load-imm
    next-token
    TY-INT exit
  then

  TOK-STRING tok-is? if
    tok-addr tok-len intern-string cg-load-str-lit
    next-token
    TY-STR exit
  then

  TOK-LPAREN tok-is? if
    next-token
    parse-expr
    TOK-RPAREN s" ')'" expect-tok
    exit
  then

  TOK-IDENT tok-is? if
    tok-addr tok-len str-dup { name u }
    next-token
    TOK-LPAREN tok-is? if
      next-token
      name u find-proc dup -1 = if
        drop s" Undefined function: " name u s+ ys-error
      then
      { pidx }
      p-ret-type pidx cells + @ TY-VOID = if
        s" Cannot use SUB in expression: " name u s+ ys-error
      then
      pidx emit-proc-call
      exit
    then
    name u lookup-var { is-loc idx ty kind }
    is-loc idx cg-load-var
    ty exit
  then

  s" Unexpected token in expression" ys-error ;

: parse-unary ( -- ty )
  TOK-MINUS tok-is? if
    next-token
    recurse { ty }
    ty TY-INT <> if s" Unary '-' requires INTEGER" ys-error then
    s"     neg x0, x0" emit-line
    TY-INT exit
  then
  TOK-PLUS tok-is? if
    next-token
    recurse exit
  then
  parse-primary ;

: parse-mul ( -- ty )
  parse-unary { ty }
  begin
    TOK-STAR tok-is? TOK-SLASH tok-is? or TOK-PERCENT tok-is? or s" MOD" tok-kw? or
  while
    ty TY-INT <> if s" Arithmetic requires INTEGER" ys-error then
    tok-type { op }
    next-token
    cg-push-x0
    parse-unary TY-INT <> if s" Arithmetic requires INTEGER" ys-error then
    s"     mov x1, x0" emit-line
    cg-pop-x0
    op TOK-STAR = if s"     mul x0, x0, x1" emit-line
    else op TOK-SLASH = if s"     sdiv x0, x0, x1" emit-line
    else
      s"     sdiv x2, x0, x1" emit-line
      s"     msub x0, x2, x1, x0" emit-line
    then then
  repeat
  ty ;

: parse-add ( -- ty )
  parse-mul { ty }
  begin
    TOK-PLUS tok-is? TOK-MINUS tok-is? or
  while
    ty TY-INT <> if s" Addition/subtraction requires INTEGER" ys-error then
    tok-type { op }
    next-token
    cg-push-x0
    parse-mul TY-INT <> if s" Addition/subtraction requires INTEGER" ys-error then
    s"     mov x1, x0" emit-line
    cg-pop-x0
    op TOK-PLUS = if
      s"     add x0, x0, x1" emit-line
    else
      s"     sub x0, x0, x1" emit-line
    then
  repeat
  ty ;

: parse-cmp ( -- ty )
  parse-add { ty }
  TOK-EQ tok-is? TOK-NEQ tok-is? or TOK-LT tok-is? or
  TOK-GT tok-is? or TOK-LE tok-is? or TOK-GE tok-is? or if
    tok-type { op }
    next-token
    cg-push-x0
    parse-add { ty2 }
    s"     mov x1, x0" emit-line
    cg-pop-x0
    ty TY-STR = ty2 TY-STR = or if
      op TOK-EQ <> op TOK-NEQ <> and if s" Strings only support = and <>" ys-error then
      s"     bl _ys_str_eq" emit-line
      op TOK-NEQ = if s"     eor x0, x0, #1" emit-line then
    else
      s"     cmp x0, x1" emit-line
      op TOK-EQ  = if s"     cset x0, eq" emit-line then
      op TOK-NEQ = if s"     cset x0, ne" emit-line then
      op TOK-LT  = if s"     cset x0, lt" emit-line then
      op TOK-GT  = if s"     cset x0, gt" emit-line then
      op TOK-LE  = if s"     cset x0, le" emit-line then
      op TOK-GE  = if s"     cset x0, ge" emit-line then
    then
    TY-INT exit
  then
  ty ;

: parse-not ( -- ty )
  s" NOT" tok-kw? if
    next-token
    recurse drop
    s"     cmp x0, #0" emit-line
    s"     cset x0, eq" emit-line
    TY-INT exit
  then
  parse-cmp ;

: parse-and ( -- ty )
  parse-not { ty }
  begin s" AND" tok-kw? while
    next-token
    cg-push-x0
    parse-not drop
    s"     mov x1, x0" emit-line
    cg-pop-x0
    s"     cmp x0, #0" emit-line
    s"     cset x0, ne" emit-line
    s"     cmp x1, #0" emit-line
    s"     cset x1, ne" emit-line
    s"     and x0, x0, x1" emit-line
    TY-INT to ty
  repeat
  ty ;

: parse-or-impl ( -- ty )
  parse-and { ty }
  begin s" OR" tok-kw? while
    next-token
    cg-push-x0
    parse-and drop
    s"     mov x1, x0" emit-line
    cg-pop-x0
    s"     orr x0, x0, x1" emit-line
    s"     cmp x0, #0" emit-line
    s"     cset x0, ne" emit-line
    TY-INT to ty
  repeat
  ty ;

' parse-or-impl is parse-expr

\ ============================================================================
\ Statement Parsers
\ ============================================================================

: parse-import ( -- )
  next-token \ consume IMPORT
  TOK-STRING tok-is? 0= if s" IMPORT expects a string filename" ys-error then
  tok-addr tok-len resolve-import { path plen }
  next-token
  expect-newline-or-eof
  path plen already-imported? 0= if
    path plen mark-imported
    path plen compile-imported-file
  then ;

: parse-store ( -- )
  next-token \ consume STORE
  TOK-IDENT tok-is? 0= if s" Expected variable name after STORE" ys-error then
  tok-addr tok-len str-dup { name u }
  next-token
  s" AS" expect-kw
  parse-type-name { ty }
  in-proc? if
    name u ty add-local { idx }
    true idx record-last-var
    TOK-EQ tok-is? if
      next-token
      parse-expr drop
      idx cg-store-local
    then
  else
    name u ty SYM-VAR 0 add-global { idx }
    false idx record-last-var
    TOK-EQ tok-is? if
      next-token
      parse-expr drop
      idx cg-store-global
    then
  then
  expect-newline-or-eof ;

: parse-const ( -- )
  next-token \ consume CONST
  TOK-IDENT tok-is? 0= if s" Expected constant name after CONST" ys-error then
  tok-addr tok-len str-dup { name u }
  next-token
  TOK-EQ s" '='" expect-tok
  1 { sign }
  TOK-MINUS tok-is? if -1 to sign next-token then
  TOK-INT tok-is? if
    tok-num sign * { val }
    next-token
    name u TY-INT SYM-CONST val add-global drop
  else TOK-STRING tok-is? sign 1 = and if
    tok-addr tok-len intern-string { sid }
    next-token
    name u TY-STR SYM-CONST sid add-global drop
  else
    s" CONST value must be an integer or string literal" ys-error
  then then
  expect-newline-or-eof ;

: parse-print ( -- )
  next-token \ consume PRINT
  TOK-NEWLINE tok-is? TOK-EOF tok-is? or if
    cg-print-nl
    skip-newlines
    exit
  then
  begin
    parse-expr cg-print-val
    TOK-COMMA tok-is?
  while
    next-token
  repeat
  cg-print-nl
  expect-newline-or-eof ;

: parse-input ( -- )
  next-token \ consume INPUT
  TOK-STRING tok-is? if
    tok-addr tok-len intern-string cg-load-str-lit
    s"     bl _ys_print_str" emit-line
    next-token
    TOK-COMMA s" ','" expect-tok
  then
  TOK-IDENT tok-is? 0= if s" Expected variable name in INPUT" ys-error then
  tok-addr tok-len lookup-var { is-loc idx ty kind }
  kind SYM-CONST = if s" Cannot INPUT into a CONST" ys-error then
  is-loc idx record-last-var
  next-token
  ty TY-STR = if
    s"     bl _ys_read_str" emit-line
  else
    s"     bl _ys_read_int" emit-line
  then
  is-loc idx cg-store-var
  expect-newline-or-eof ;

: parse-block-until-if ( -- )
  begin
    skip-newlines
    TOK-EOF tok-is? if s" Unexpected EOF inside IF block" ys-error then
    s" ELSE" tok-kw? s" ELSEIF" tok-kw? or s" END" tok-kw? or 0=
  while
    parse-stmt
  repeat ;

: parse-if ( -- )
  next-token \ consume IF
  new-label { end-lbl }
  begin
    parse-expr drop
    s" THEN" expect-kw
    expect-newline-or-eof
    new-label { next-lbl }
    next-lbl cg-jump-false
    parse-block-until-if
    s" ELSEIF" tok-kw? if
      end-lbl cg-jump
      next-lbl emit-lbl-def
      next-token
      false
    else s" ELSE" tok-kw? if
      end-lbl cg-jump
      next-lbl emit-lbl-def
      next-token
      expect-newline-or-eof
      begin
        skip-newlines
        TOK-EOF tok-is? if s" Unexpected EOF inside ELSE block" ys-error then
        s" END" tok-kw? 0=
      while
        parse-stmt
      repeat
      true
    else
      next-lbl emit-lbl-def
      true
    then then
  until
  s" END" expect-kw
  s" IF" expect-kw
  end-lbl emit-lbl-def
  expect-newline-or-eof ;

: parse-case-body ( -- )
  begin
    skip-newlines
    TOK-EOF tok-is? if s" Unexpected EOF inside CASE block" ys-error then
    s" CASE" tok-kw? s" END" tok-kw? or s" LOOP" tok-kw? or 0=
  while
    parse-stmt
  repeat ;

: parse-cases-and-dispatch { is-for-case? end-lbl -- }
  \ Assumes switch value is stored in [sp] (top of stack, 16-byte slot)
  \ Wait: inner statements also use sp! So we store switch value in _ys_inbuf? No!
  \ Even simpler: push it? No, inner statements push/pop!
  \ Wait: we can allocate a temp global variable slot for switch value!
  s" __switch_tmp" TY-INT SYM-VAR 0 add-global { sw-idx }
  sw-idx cg-store-global
  0 { next-case-lbl }
  false { has-case }
  begin
    skip-newlines
    s" CASE" tok-kw?
  while
    has-case if
      end-lbl cg-jump
      next-case-lbl emit-lbl-def
    then
    true to has-case
    next-token \ consume CASE
    s" ELSE" tok-kw? if
      next-token
      expect-newline-or-eof
      0 to next-case-lbl
      parse-case-body
    else
      new-label to next-case-lbl
      parse-expr drop \ case value in x0
      s"     mov x1, x0" emit-line
      sw-idx cg-load-global
      s"     cmp x0, x1" emit-line
      s"     b.ne " emit-str next-case-lbl emit-lbl-name emit-nl
      expect-newline-or-eof
      parse-case-body
    then
  repeat
  end-lbl emit-lbl-def
  next-case-lbl 0<> if
    \ If last case didn't match, jump to end-lbl (already there if we emit next-case-lbl before end-lbl)
  then ;

\ Clean version of parse-cases-and-dispatch with exact label placement:
: parse-cases-clean { end-lbl -- }
  s" __switch_tmp" TY-INT SYM-VAR 0 add-global { sw-idx }
  sw-idx cg-store-global
  0 { next-lbl }
  begin
    skip-newlines
    s" CASE" tok-kw?
  while
    next-lbl 0<> if
      end-lbl cg-jump
      next-lbl emit-lbl-def
      0 to next-lbl
    then
    next-token \ consume CASE
    s" ELSE" tok-kw? if
      next-token
      expect-newline-or-eof
      parse-case-body
    else
      new-label to next-lbl
      parse-expr drop
      s"     mov x1, x0" emit-line
      sw-idx cg-load-global
      s"     cmp x0, x1" emit-line
      s"     b.ne " emit-str next-lbl emit-lbl-name emit-nl
      expect-newline-or-eof
      parse-case-body
    then
  repeat
  next-lbl 0<> if next-lbl emit-lbl-def then
  end-lbl emit-lbl-def ;

: parse-select-case ( -- )
  next-token \ consume SELECT
  s" CASE" expect-kw
  parse-expr drop
  expect-newline-or-eof
  new-label { end-lbl }
  end-lbl parse-cases-clean
  s" END" expect-kw
  s" SELECT" expect-kw
  expect-newline-or-eof ;

: parse-for-case ( -- )
  \ Handles: FOR CASE 1-3 WHERE: ... CASE 1 ... LOOP UNTIL <cond>
  \ Or:      FOR CASE <var> WHERE: ... CASE 1 ... LOOP UNTIL <cond>
  next-token \ consume CASE
  false { has-explicit-var? }
  -1 { disp-loc }
  -1 { disp-idx }
  TOK-INT tok-is? if
    \ Range like 1-3: skip start, optional -end
    next-token
    TOK-MINUS tok-is? if
      next-token
      TOK-INT tok-is? if next-token then
    then
  else TOK-IDENT tok-is? if
    s" WHERE" tok-kw? 0= if
      tok-addr tok-len lookup-var drop drop to disp-idx to disp-loc
      true to has-explicit-var?
      next-token
    then
  then then
  s" WHERE" expect-kw
  TOK-COLON tok-is? if next-token then
  expect-newline-or-eof

  new-label { top-lbl }
  new-label { after-cases-lbl }
  new-label { exit-lbl }
  exit-lbl push-loop-exit

  top-lbl emit-lbl-def
  \ Allow optional setup statements (e.g. INPUT) between WHERE: and first CASE
  begin
    skip-newlines
    TOK-EOF tok-is? if s" Unexpected EOF inside FOR CASE" ys-error then
    s" CASE" tok-kw? 0=
  while
    parse-stmt
  repeat
  has-explicit-var? 0= if
    last-var-is-local to disp-loc
    last-var-idx to disp-idx
  then
  disp-idx -1 = if s" No variable available for FOR CASE dispatch" ys-error then
  disp-loc disp-idx cg-load-var
  after-cases-lbl parse-cases-clean

  s" LOOP" expect-kw
  s" UNTIL" tok-kw? if
    next-token
    parse-expr drop
    top-lbl cg-jump-false
  else s" WHILE" tok-kw? if
    next-token
    parse-expr drop
    top-lbl cg-jump-true
  else
    top-lbl cg-jump
  then then
  exit-lbl emit-lbl-def
  pop-loop-exit
  expect-newline-or-eof ;

: parse-for-numeric ( -- )
  \ FOR <var> = <start> TO <end> [STEP <step>] ... NEXT [<var>]
  TOK-IDENT tok-is? 0= if s" Expected loop variable after FOR" ys-error then
  tok-addr tok-len lookup-var { is-loc idx ty kind }
  kind SYM-CONST = if s" Cannot use CONST as FOR loop variable" ys-error then
  next-token
  TOK-EQ s" '='" expect-tok
  parse-expr drop
  is-loc idx cg-store-var
  s" TO" expect-kw
  parse-expr drop
  \ Store limit in a temp global
  s" __for_limit" TY-INT SYM-VAR 0 add-global { lim-idx }
  lim-idx cg-store-global
  1 { step-val }
  s" STEP" tok-kw? if
    next-token
    1 { sgn }
    TOK-MINUS tok-is? if -1 to sgn next-token then
    TOK-INT tok-is? 0= if s" STEP requires integer literal" ys-error then
    tok-num sgn * to step-val
    next-token
  then
  expect-newline-or-eof

  new-label { top-lbl }
  new-label { exit-lbl }
  exit-lbl push-loop-exit
  top-lbl emit-lbl-def

  is-loc idx cg-load-var
  s"     mov x1, x0" emit-line
  lim-idx cg-load-global
  s"     cmp x1, x0" emit-line
  step-val 0 >= if
    s"     b.gt " emit-str exit-lbl emit-lbl-name emit-nl
  else
    s"     b.lt " emit-str exit-lbl emit-lbl-name emit-nl
  then

  begin
    skip-newlines
    TOK-EOF tok-is? if s" Unexpected EOF inside FOR loop" ys-error then
    s" NEXT" tok-kw? 0=
  while
    parse-stmt
  repeat
  s" NEXT" expect-kw
  TOK-IDENT tok-is? if next-token then
  expect-newline-or-eof

  is-loc idx cg-load-var
  s"     mov x1, x0" emit-line
  step-val cg-load-imm
  s"     add x0, x1, x0" emit-line
  is-loc idx cg-store-var
  top-lbl cg-jump
  exit-lbl emit-lbl-def
  pop-loop-exit ;

: parse-for ( -- )
  next-token \ consume FOR
  s" CASE" tok-kw? if
    parse-for-case
  else
    parse-for-numeric
  then ;

: parse-do ( -- )
  next-token \ consume DO
  expect-newline-or-eof
  new-label { top-lbl }
  new-label { exit-lbl }
  exit-lbl push-loop-exit
  top-lbl emit-lbl-def
  begin
    skip-newlines
    TOK-EOF tok-is? if s" Unexpected EOF inside DO loop" ys-error then
    s" LOOP" tok-kw? 0=
  while
    parse-stmt
  repeat
  s" LOOP" expect-kw
  s" UNTIL" tok-kw? if
    next-token
    parse-expr drop
    top-lbl cg-jump-false
  else s" WHILE" tok-kw? if
    next-token
    parse-expr drop
    top-lbl cg-jump-true
  else
    top-lbl cg-jump
  then then
  exit-lbl emit-lbl-def
  pop-loop-exit
  expect-newline-or-eof ;

: parse-while ( -- )
  next-token \ consume WHILE
  new-label { top-lbl }
  new-label { exit-lbl }
  exit-lbl push-loop-exit
  top-lbl emit-lbl-def
  parse-expr drop
  exit-lbl cg-jump-false
  expect-newline-or-eof
  begin
    skip-newlines
    TOK-EOF tok-is? if s" Unexpected EOF inside WHILE loop" ys-error then
    s" WEND" tok-kw? s" END" tok-kw? or 0=
  while
    parse-stmt
  repeat
  s" WEND" tok-kw? if
    next-token
  else
    s" END" expect-kw
    s" WHILE" expect-kw
  then
  top-lbl cg-jump
  exit-lbl emit-lbl-def
  pop-loop-exit
  expect-newline-or-eof ;

: parse-exit ( -- )
  next-token \ consume EXIT
  s" DO" tok-kw? s" FOR" tok-kw? or s" WHILE" tok-kw? or if next-token then
  current-loop-exit cg-jump
  expect-newline-or-eof ;

: parse-sub-or-func { is-func? -- }
  next-token \ consume SUB or FUNC
  in-proc? if s" Nested SUB/FUNC not allowed" ys-error then
  TOK-IDENT tok-is? 0= if s" Expected procedure name" ys-error then
  tok-addr tok-len str-dup { name u }
  next-token

  name u TY-VOID add-proc { pidx }
  reset-locals
  true to in-proc?

  \ Parse parameter list
  TOK-LPAREN tok-is? if
    next-token
    TOK-RPAREN tok-is? 0= if
      begin
        TOK-IDENT tok-is? 0= if s" Expected parameter name" ys-error then
        tok-addr tok-len str-dup { pname pu }
        next-token
        s" AS" expect-kw
        parse-type-name { pty }
        pname pu pty add-local drop
        pidx pty proc-add-param
        TOK-COMMA tok-is?
      while
        next-token
      repeat
    then
    TOK-RPAREN s" ')'" expect-tok
  then

  is-func? if
    s" AS" expect-kw
    parse-type-name { rty }
    rty p-ret-type pidx cells + !
    rty to proc-ret-type
  else
    TY-VOID to proc-ret-type
  then
  expect-newline-or-eof

  new-label { after-lbl }
  new-label to proc-end-label

  \ Jump around procedure body if inline in _main
  after-lbl cg-jump

  s" _ys_fn_" emit-str pidx emit-num s" :" emit-line
  s"     stp x29, x30, [sp, #-16]!" emit-line
  s"     mov x29, sp" emit-line
  s"     sub sp, sp, #512" emit-line

  \ Store incoming x0..x(cnt-1) into parameter local slots
  p-param-cnt pidx cells + @ 0 ?do
    s"     mov x0, x" emit-str i emit-num emit-nl
    i cg-store-local
  loop

  begin
    skip-newlines
    TOK-EOF tok-is? if s" Unexpected EOF inside SUB/FUNC" ys-error then
    s" END" tok-kw? 0=
  while
    parse-stmt
  repeat
  s" END" expect-kw
  is-func? if s" FUNC" expect-kw else s" SUB" expect-kw then
  expect-newline-or-eof

  proc-end-label emit-lbl-def
  s"     mov sp, x29" emit-line
  s"     ldp x29, x30, [sp], #16" emit-line
  s"     ret" emit-line
  after-lbl emit-lbl-def

  false to in-proc?
  reset-locals ;

: parse-return ( -- )
  next-token \ consume RETURN
  in-proc? 0= if s" RETURN outside of SUB/FUNC" ys-error then
  proc-ret-type TY-VOID <> if
    parse-expr drop
  then
  proc-end-label cg-jump
  expect-newline-or-eof ;

: parse-call-or-assign ( -- )
  s" CALL" tok-kw? if
    next-token
    TOK-IDENT tok-is? 0= if s" Expected SUB name after CALL" ys-error then
    tok-addr tok-len str-dup { name u }
    next-token
    name u find-proc dup -1 = if drop s" Undefined SUB: " name u s+ ys-error then
    { pidx }
    TOK-LPAREN s" '('" expect-tok
    pidx emit-proc-call drop
    expect-newline-or-eof
    exit
  then

  s" LET" tok-kw? if next-token then
  TOK-IDENT tok-is? 0= if s" Expected identifier" ys-error then
  tok-addr tok-len str-dup { name u }
  next-token
  TOK-LPAREN tok-is? if
    next-token
    name u find-proc dup -1 = if drop s" Undefined SUB/FUNC: " name u s+ ys-error then
    emit-proc-call drop
    expect-newline-or-eof
    exit
  then
  TOK-EQ s" '='" expect-tok
  name u lookup-var { is-loc idx ty kind }
  kind SYM-CONST = if s" Cannot assign to CONST" ys-error then
  parse-expr drop
  is-loc idx cg-store-var
  expect-newline-or-eof ;

: parse-stmt-impl ( -- )
  skip-newlines
  TOK-EOF tok-is? if exit then

  s" IMPORT" tok-kw? if parse-import exit then
  s" STORE"  tok-kw? if parse-store  exit then
  s" CONST"  tok-kw? if parse-const  exit then
  s" PRINT"  tok-kw? if parse-print  exit then
  s" INPUT"  tok-kw? if parse-input  exit then
  s" IF"     tok-kw? if parse-if     exit then
  s" SELECT" tok-kw? if parse-select-case exit then
  s" FOR"    tok-kw? if parse-for    exit then
  s" DO"     tok-kw? if parse-do     exit then
  s" WHILE"  tok-kw? if parse-while  exit then
  s" EXIT"   tok-kw? if parse-exit   exit then
  s" SUB"    tok-kw? if false parse-sub-or-func exit then
  s" FUNC"   tok-kw? if true  parse-sub-or-func exit then
  s" RETURN" tok-kw? if parse-return exit then

  parse-call-or-assign ;

' parse-stmt-impl is parse-stmt

: compile-imported-file-impl { path plen -- }
  \ Save current lexer state in locals
  src-buf src-len src-pos
  cur-file-addr cur-file-len cur-line
  tok-type tok-addr tok-len tok-num tok-line
  { sb sl sp cfa cfl cl tt ta tl tn tline }

  path plen load-source-file
  next-token
  begin
    skip-newlines
    TOK-EOF tok-is? 0=
  while
    parse-stmt
  repeat

  \ Restore lexer state
  sb to src-buf  sl to src-len  sp to src-pos
  cfa to cur-file-addr  cfl to cur-file-len  cl to cur-line
  tt to tok-type  ta to tok-addr  tl to tok-len  tn to tok-num  tline to tok-line ;

' compile-imported-file-impl is compile-imported-file
