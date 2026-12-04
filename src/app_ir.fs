\ Y# Compiler - Cross-Platform App IR & 3-File Parser
\ Handles backend.ys, styles.ys, app.ys, and .ysm modules
\ Written in ANS Forth / Gforth

\ ============================================================================
\ Style Configuration (from styles.ys & app.ys)
\ ============================================================================

960 value style-win-w
630 value style-win-h
160 value style-btn-w
36  value style-btn-h
220 value style-sidebar-w
14  value style-font-size
24  value style-title-size
8   value style-corner-radius
0 value style-app-title-a
0 value style-app-title-u
s" Y# App" to style-app-title-u to style-app-title-a
: style-app-title ( -- a u ) style-app-title-a style-app-title-u ;
0 value style-accent-a
0 value style-accent-u
: style-accent ( -- a u ) style-accent-a style-accent-u ;
false value style-closing-immediate?

\ ============================================================================
\ UI Sidebar & Element IR
\ ============================================================================

1 constant UI-TITLE
2 constant UI-DIVIDER
3 constant UI-TEXT
4 constant UI-BUTTON
5 constant UI-SEGMENTED-LIST
6 constant UI-GRID
7 constant UI-INPUT
8 constant UI-PANE-EDITOR

0 constant SRC-PATH
1 constant SRC-FUNC
2 constant SRC-URL

\ Multi-Window Registry (window 0 = main app.ys, 1+ = imported .ysm windows)
8 constant max-windows
create win-name-a max-windows cells allot
create win-name-u max-windows cells allot
1 value win-count
0 value cur-win

s" main" win-name-u ! win-name-a !

: add-window { na nu -- idx }
  win-count max-windows >= if s" Too many windows" ys-error then
  win-count { idx }
  na nu str-dup win-name-u idx cells + ! win-name-a idx cells + !
  win-count 1+ to win-count
  idx ;

: find-window { na nu -- idx | -1 }
  win-count 0 ?do
    win-name-a i cells + @ win-name-u i cells + @ na nu str-eq-ci? if
      i unloop exit
    then
  loop
  -1 ;

32 constant max-cases
create sc-label-a max-cases cells allot
create sc-label-u max-cases cells allot
create sc-elem-start max-cases cells allot
create sc-elem-count max-cases cells allot
create sc-win max-cases cells allot
0 value sc-count

256 constant max-ui-elems
create ue-kind       max-ui-elems cells allot
create ue-text-a     max-ui-elems cells allot
create ue-text-u     max-ui-elems cells allot
create ue-extra-a    max-ui-elems cells allot
create ue-extra-u    max-ui-elems cells allot
create ue-src-kind   max-ui-elems cells allot
create ue-allow-open max-ui-elems cells allot
create ue-grid-cols  max-ui-elems cells allot
0 value ue-count

\ Cards (modal overlay popups)
16 constant max-cards
create card-img-a     max-cards cells allot
create card-img-u     max-cards cells allot
create card-align-top max-cards cells allot
create card-head-a    max-cards cells allot
create card-head-u    max-cards cells allot
create card-body-a    max-cards cells allot
create card-body-u    max-cards cells allot
create card-win       max-cards cells allot
0 value card-count

\ Titlebar Buttons (FOR TITLEBAR WHERE:)
0 constant TB-ACT-CARD
1 constant TB-ACT-PRINT
2 constant TB-ACT-SUB
3 constant TB-ACT-NEW-WIN
4 constant TB-ACT-FONT
5 constant TB-ACT-SAVEAS

\ Export / Takeout formats for INPUT AS PANE
false value takeout-md?
false value takeout-pdf?
false value takeout-txt?

16 constant max-tb-items
create tb-label-a  max-tb-items cells allot
create tb-label-u  max-tb-items cells allot
create tb-act-kind max-tb-items cells allot
create tb-extra    max-tb-items cells allot
create tb-sub-a    max-tb-items cells allot
create tb-sub-u    max-tb-items cells allot
create tb-win      max-tb-items cells allot
0 value tb-count

\ Menubar Menus & Items (FOR MENUBAR WHERE:)
0 constant MI-ITEM
1 constant MI-DIVIDER

16  constant max-menus
create mb-title-a     max-menus cells allot
create mb-title-u     max-menus cells allot
create mb-item-start  max-menus cells allot
create mb-item-count  max-menus cells allot
0 value mb-count

128 constant max-menu-items
create mi-kind       max-menu-items cells allot
create mi-label-a    max-menu-items cells allot
create mi-label-u    max-menu-items cells allot
create mi-shortcut-a max-menu-items cells allot
create mi-shortcut-u max-menu-items cells allot
0 value mi-count

: add-menu { ta tu -- idx }
  mb-count max-menus >= if s" Too many MENUBAR SUB entries" ys-error then
  mb-count { idx }
  ta tu str-dup mb-title-u idx cells + ! mb-title-a idx cells + !
  mi-count mb-item-start idx cells + !
  0 mb-item-count idx cells + !
  mb-count 1+ to mb-count
  idx ;

: add-menu-item { midx kind la lu sa su -- }
  mi-count max-menu-items >= if s" Too many MENUBAR items" ys-error then
  mi-count { idx }
  kind mi-kind idx cells + !
  la lu str-dup mi-label-u idx cells + ! mi-label-a idx cells + !
  sa su str-dup mi-shortcut-u idx cells + ! mi-shortcut-a idx cells + !
  mi-count 1+ to mi-count
  mb-item-count midx cells + @ 1+
  mb-item-count midx cells + ! ;

: add-card ( -- idx )
  card-count max-cards >= if s" Too many CARD definitions" ys-error then
  card-count { idx }
  0 card-img-a idx cells + !  0 card-img-u idx cells + !
  false card-align-top idx cells + !
  0 card-head-a idx cells + ! 0 card-head-u idx cells + !
  0 card-body-a idx cells + ! 0 card-body-u idx cells + !
  cur-win card-win idx cells + !
  card-count 1+ to card-count
  idx ;

: add-tb-item { la lu kind extra sa su -- }
  tb-count max-tb-items >= if s" Too many TITLEBAR items" ys-error then
  tb-count { idx }
  la lu str-dup tb-label-u idx cells + ! tb-label-a idx cells + !
  kind  tb-act-kind idx cells + !
  extra tb-extra    idx cells + !
  sa su str-dup tb-sub-u idx cells + ! tb-sub-a idx cells + !
  cur-win tb-win idx cells + !
  tb-count 1+ to tb-count ;

: add-sidebar-case { la lu -- idx }
  sc-count max-cases >= if s" Too many sidebar CASE entries" ys-error then
  sc-count { idx }
  la lu str-dup sc-label-u idx cells + ! sc-label-a idx cells + !
  ue-count sc-elem-start idx cells + !
  0 sc-elem-count idx cells + !
  cur-win sc-win idx cells + !
  sc-count 1+ to sc-count
  idx ;

: add-ui-elem { case-idx kind ta tu ea eu skind allow-open? -- }
  ue-count max-ui-elems >= if s" Too many UI elements" ys-error then
  ue-count { idx }
  kind        ue-kind       idx cells + !
  ta tu str-dup ue-text-u   idx cells + ! ue-text-a  idx cells + !
  ea eu str-dup ue-extra-u  idx cells + ! ue-extra-a idx cells + !
  skind       ue-src-kind   idx cells + !
  allow-open? ue-allow-open idx cells + !
  0           ue-grid-cols  idx cells + !
  ue-count 1+ to ue-count
  sc-elem-count case-idx cells + @ 1+
  sc-elem-count case-idx cells + ! ;

\ ============================================================================
\ Backend Declarations IR (Globals, Constants, Subs/Funcs)
\ ============================================================================

128 constant max-app-vars
create av-name-a max-app-vars cells allot
create av-name-u max-app-vars cells allot
create av-type   max-app-vars cells allot
create av-const? max-app-vars cells allot
create av-init-a max-app-vars cells allot
create av-init-u max-app-vars cells allot
0 value av-count

: add-app-var { na nu ty const? ia iu -- }
  av-count 0 ?do
    av-name-a i cells + @ av-name-u i cells + @ na nu str-eq-ci? if
      unloop exit
    then
  loop
  av-count max-app-vars >= if s" Too many app variables" ys-error then
  av-count { idx }
  na nu str-dup av-name-u idx cells + ! av-name-a idx cells + !
  ty            av-type   idx cells + !
  const?        av-const? idx cells + !
  ia iu str-dup av-init-u idx cells + ! av-init-a idx cells + !
  av-count 1+ to av-count ;

\ Backend procedures (SUB / FUNC) with body statements
1 constant BKS-STORE
2 constant BKS-ASSIGN
3 constant BKS-PRINT
4 constant BKS-RETURN
5 constant BKS-CALL
6 constant BKS-IF
7 constant BKS-ELSE
8 constant BKS-ENDIF

512 constant max-bk-stmts
create bs-kind max-bk-stmts cells allot
create bs-lhs-a max-bk-stmts cells allot
create bs-lhs-u max-bk-stmts cells allot
create bs-rhs-a max-bk-stmts cells allot
create bs-rhs-u max-bk-stmts cells allot
create bs-extra max-bk-stmts cells allot  \ type for STORE, etc.
0 value bs-count

64 constant max-bk-procs
8  constant max-bk-params
create bp-name-a    max-bk-procs cells allot
create bp-name-u    max-bk-procs cells allot
create bp-ret-ty    max-bk-procs cells allot
create bp-pcnt      max-bk-procs cells allot
create bp-pname-a   max-bk-procs max-bk-params * cells allot
create bp-pname-u   max-bk-procs max-bk-params * cells allot
create bp-pty       max-bk-procs max-bk-params * cells allot
create bp-stmt-s    max-bk-procs cells allot
create bp-stmt-n    max-bk-procs cells allot
0 value bp-count

: add-bk-proc { na nu rty -- idx }
  bp-count max-bk-procs >= if s" Too many backend SUB/FUNC" ys-error then
  bp-count { idx }
  na nu str-dup bp-name-u idx cells + ! bp-name-a idx cells + !
  rty bp-ret-ty idx cells + !
  0   bp-pcnt   idx cells + !
  bs-count bp-stmt-s idx cells + !
  0   bp-stmt-n idx cells + !
  bp-count 1+ to bp-count
  idx ;

: bk-proc-add-param { pidx na nu ty -- }
  bp-pcnt pidx cells + @ { c }
  c max-bk-params >= if s" Too many parameters" ys-error then
  pidx max-bk-params * c + { slot }
  na nu str-dup bp-pname-u slot cells + ! bp-pname-a slot cells + !
  ty bp-pty slot cells + !
  c 1+ bp-pcnt pidx cells + ! ;

: add-bk-stmt { pidx kind la lu ra ru extra -- }
  bs-count max-bk-stmts >= if s" Too many backend statements" ys-error then
  bs-count { idx }
  kind  bs-kind  idx cells + !
  la lu str-dup bs-lhs-u idx cells + ! bs-lhs-a idx cells + !
  ra ru str-dup bs-rhs-u idx cells + ! bs-rhs-a idx cells + !
  extra bs-extra idx cells + !
  bs-count 1+ to bs-count
  pidx -1 <> if
    bp-stmt-n pidx cells + @ 1+
    bp-stmt-n pidx cells + !
  then ;

\ ============================================================================
\ Expression-to-String Helper (captures Y# expr tokens for cross-target emit)
\ ============================================================================

create expr-buf 4096 allot
0 value expr-buf-len

: eb-reset ( -- ) 0 to expr-buf-len ;

: eb-append { addr u -- }
  expr-buf-len u + 4096 >= if s" Expression too long" ys-error then
  addr expr-buf expr-buf-len + u cmove
  expr-buf-len u + to expr-buf-len ;

: eb-append-num ( n -- )
  s>d tuck dabs <# #s rot sign #> eb-append ;

: eb-append-quoted { addr u -- }
  s\" \"" eb-append
  addr u eb-append
  s\" \"" eb-append ;

: eb-append-current-token ( -- )
  TOK-STRING tok-is? if tok-addr tok-len eb-append-quoted exit then
  TOK-INT tok-is? if tok-num eb-append-num exit then
  TOK-PLUS tok-is? if s"  + " eb-append exit then
  TOK-MINUS tok-is? if s"  - " eb-append exit then
  TOK-STAR tok-is? if s"  * " eb-append exit then
  TOK-SLASH tok-is? if s"  / " eb-append exit then
  TOK-PERCENT tok-is? if s"  % " eb-append exit then
  TOK-EQ tok-is? if s"  == " eb-append exit then
  TOK-NEQ tok-is? if s"  != " eb-append exit then
  TOK-LT tok-is? if s"  < " eb-append exit then
  TOK-GT tok-is? if s"  > " eb-append exit then
  TOK-LE tok-is? if s"  <= " eb-append exit then
  TOK-GE tok-is? if s"  >= " eb-append exit then
  TOK-LPAREN tok-is? if s" (" eb-append exit then
  TOK-RPAREN tok-is? if s" )" eb-append exit then
  TOK-COMMA tok-is? if s" , " eb-append exit then
  s" AND" tok-kw? if s"  && " eb-append exit then
  s" OR"  tok-kw? if s"  || " eb-append exit then
  s" NOT" tok-kw? if s" !" eb-append exit then
  s" MOD" tok-kw? if s"  % " eb-append exit then
  TOK-IDENT tok-is? if tok-addr tok-len eb-append exit then ;

: capture-expr-until-eol-or-then ( stop-on-then? -- addr u )
  { stop-then? }
  eb-reset
  begin
    TOK-NEWLINE tok-is? TOK-EOF tok-is? or 0=
    stop-then? if s" THEN" tok-kw? 0= and then
  while
    eb-append-current-token
    next-token
  repeat
  expr-buf expr-buf-len str-dup ;

\ ============================================================================
\ Style & App Statement Parsers
\ ============================================================================

: parse-x-dimension ( addr u -- h )
  \ Parses "x35" or "X600" -> integer
  dup 2 < if 2drop s" Expected WxH dimension" ys-error then
  over c@ upchar [char] X <> if 2drop s" Expected 'x' in WxH dimension" ys-error then
  1- swap 1+ swap
  0 { val }
  0 ?do
    dup i + c@ dup is-digit? 0= if drop 2drop s" Invalid height in WxH" ys-error then
    [char] 0 - val 10 * + to val
  loop
  drop val ;

: parse-set-stmt ( -- )
  next-token \ consume SET
  s" WINDOW" tok-kw? if
    next-token
    s" SIZE" expect-kw
    s" AS" expect-kw
    TOK-INT tok-is? 0= if s" Expected width in WINDOW SIZE" ys-error then
    tok-num { w }
    next-token
    TOK-IDENT tok-is? 0= if s" Expected x<height> in WINDOW SIZE" ys-error then
    tok-addr tok-len parse-x-dimension { h }
    next-token
    w 200 <= h 120 <= and if
      w 12 * to style-win-w
      h 18 * to style-win-h
    else
      w to style-win-w
      h to style-win-h
    then
    expect-newline-or-eof
    exit
  then
  s" BUTTON" tok-kw? if
    next-token
    s" WIDTH" tok-kw? if
      next-token s" AS" expect-kw
      tok-num to style-btn-w next-token
    else s" HEIGHT" tok-kw? if
      next-token s" AS" expect-kw
      tok-num to style-btn-h next-token
    else
      s" Expected WIDTH or HEIGHT after SET BUTTON" ys-error
    then then
    expect-newline-or-eof exit
  then
  s" SIDEBAR" tok-kw? if
    next-token s" WIDTH" expect-kw s" AS" expect-kw
    tok-num to style-sidebar-w next-token
    expect-newline-or-eof exit
  then
  s" FONT" tok-kw? if
    next-token s" SIZE" expect-kw s" AS" expect-kw
    tok-num to style-font-size next-token
    expect-newline-or-eof exit
  then
  s" TITLE" tok-kw? if
    next-token s" SIZE" expect-kw s" AS" expect-kw
    tok-num to style-title-size next-token
    expect-newline-or-eof exit
  then
  s" CORNER" tok-kw? if
    next-token s" RADIUS" expect-kw s" AS" expect-kw
    tok-num to style-corner-radius next-token
    expect-newline-or-eof exit
  then
  s" APP" tok-kw? if
    next-token s" TITLE" expect-kw s" AS" expect-kw
    TOK-STRING tok-is? 0= if s" Expected string for APP TITLE" ys-error then
    tok-addr tok-len str-dup to style-app-title-u to style-app-title-a
    next-token
    expect-newline-or-eof exit
  then
  s" ACCENT" tok-kw? if
    next-token s" AS" expect-kw
    TOK-STRING tok-is? if
      tok-addr tok-len str-dup to style-accent-u to style-accent-a
      next-token
    else
      eb-reset
      begin TOK-NEWLINE tok-is? 0= TOK-EOF tok-is? 0= and while
        TOK-INT tok-is? if tok-num eb-append-num
        else TOK-IDENT tok-is? if tok-addr tok-len eb-append
        then then
        next-token
      repeat
      expr-buf expr-buf-len str-dup to style-accent-u to style-accent-a
    then
    expect-newline-or-eof exit
  then
  s" CLOSING" tok-kw? if
    next-token s" AS" expect-kw
    s" IMMEDIATE" tok-kw? if
      true to style-closing-immediate? next-token
    else s" DEFAULT" tok-kw? s" BACKGROUND" tok-kw? or if
      false to style-closing-immediate? next-token
    else
      s" Expected IMMEDIATE or DEFAULT after SET CLOSING AS" ys-error
    then then
    expect-newline-or-eof exit
  then
  s" Unknown SET property" ys-error ;

0 value last-pull-allow-open?
0 value last-pull-align-top?

: parse-pull-mods ( -- )
  false to last-pull-allow-open?
  false to last-pull-align-top?
  begin s" AND" tok-kw? while
    next-token
    s" ALLOW" tok-kw? if
      next-token s" OPENING" expect-kw
      true to last-pull-allow-open?
    else s" ALIGN" tok-kw? if
      next-token s" TOP" expect-kw
      true to last-pull-align-top?
    else
      s" Unknown modifier after PULL FROM ... AND" ys-error
    then then
  repeat ;

: parse-pull-from ( -- skind sa su )
  s" PULL" expect-kw
  s" FROM" expect-kw
  s" LINK" tok-kw? if
    next-token
    TOK-STRING tok-is? 0= if s" PULL FROM LINK expects a URL string" ys-error then
    tok-addr tok-len str-dup { sa su }
    next-token
    parse-pull-mods
    SRC-URL sa su exit
  then
  TOK-STRING tok-is? if
    tok-addr tok-len str-dup { sa su }
    next-token
    parse-pull-mods
    SRC-PATH sa su exit
  then
  TOK-SLASH tok-is? if
    read-rest-of-path { sa su }
    parse-pull-mods
    SRC-PATH sa su exit
  then
  TOK-IDENT tok-is? if
    tok-addr tok-len str-dup { sa su }
    next-token
    TOK-LPAREN tok-is? if
      next-token TOK-RPAREN s" ')'" expect-tok
    then
    parse-pull-mods
    SRC-FUNC sa su exit
  then
  s" Expected path or function after PULL FROM" ys-error ;

: parse-one-display-elem { cidx -- }
  s" DISPLAY" tok-kw? if
    next-token
    TOK-COLON tok-is? if next-token then
    expect-newline-or-eof
    exit
  then
  s" TITLE" tok-kw? if
    next-token
    TOK-STRING tok-is? 0= if s" TITLE expects a string" ys-error then
    cidx UI-TITLE tok-addr tok-len s" " 0 false add-ui-elem
    next-token expect-newline-or-eof
    exit
  then
  s" DIVIDER" tok-kw? if
    next-token
    cidx UI-DIVIDER s" " s" " 0 false add-ui-elem
    expect-newline-or-eof
    exit
  then
  s" TEXT" tok-kw? if
    next-token
    TOK-STRING tok-is? 0= if s" TEXT expects a string" ys-error then
    cidx UI-TEXT tok-addr tok-len s" " 0 false add-ui-elem
    next-token expect-newline-or-eof
    exit
  then
  s" BUTTON" tok-kw? if
    next-token
    TOK-STRING tok-is? 0= if s" BUTTON expects a label string" ys-error then
    tok-addr tok-len str-dup { la lu }
    next-token
    s" ON" tok-kw? if next-token s" CLICK" expect-kw then
    s" CALL" tok-kw? if next-token then
    TOK-IDENT tok-is? 0= if s" Expected action SUB name for BUTTON" ys-error then
    tok-addr tok-len str-dup { aa au }
    next-token
    TOK-LPAREN tok-is? if next-token TOK-RPAREN s" ')'" expect-tok then
    cidx UI-BUTTON la lu aa au 0 false add-ui-elem
    expect-newline-or-eof
    exit
  then
  s" SEGMENTED_LIST" tok-kw? s" LIST" tok-kw? or if
    next-token
    TOK-COLON tok-is? if next-token then
    expect-newline-or-eof
    parse-pull-from { sk sa su }
    expect-newline-or-eof
    cidx UI-SEGMENTED-LIST s" " sa su sk last-pull-allow-open? add-ui-elem
    exit
  then
  s" GRID" tok-kw? if
    next-token
    TOK-COLON tok-is? if next-token then
    expect-newline-or-eof
    0 { gcols }
    skip-newlines
    s" SET" tok-kw? if
      next-token
      s" GRID" expect-kw
      s" AT" expect-kw
      TOK-INT tok-is? 0= if s" Expected column count" ys-error then
      tok-num to gcols
      next-token
      s" COLUMNS" tok-kw? s" COLUMN" tok-kw? or if next-token then
      expect-newline-or-eof
    then
    parse-pull-from { sk sa su }
    expect-newline-or-eof
    cidx UI-GRID s" " sa su sk last-pull-allow-open? add-ui-elem
    gcols ue-grid-cols ue-count 1- cells + !
    exit
  then
  s" INPUT" tok-kw? if
    next-token
    s" AS" tok-kw? if
      next-token
      s" PANE" expect-kw
      TOK-COLON tok-is? if next-token then
      expect-newline-or-eof
      false { is-md? }
      begin
        skip-newlines
        s" FORMAT" tok-kw? s" ALLOW" tok-kw? or
      while
        s" FORMAT" tok-kw? if
          next-token
          s" AS" expect-kw
          s" MARKDOWN" tok-kw? if true to is-md? next-token
          else TOK-IDENT tok-is? if next-token
          then then
          expect-newline-or-eof
        else
          \ ALLOW TAKEOUT AS MARKDOWN, PDF, TXT
          next-token
          s" TAKEOUT" expect-kw
          s" AS" expect-kw
          begin
            s" MARKDOWN" tok-kw? if true to takeout-md? next-token
            else s" PDF" tok-kw? if true to takeout-pdf? next-token
            else s" TXT" tok-kw? if true to takeout-txt? next-token
            else TOK-IDENT tok-is? if next-token
            then then then then
            TOK-COMMA tok-is?
          while
            next-token
          repeat
          expect-newline-or-eof
        then
      repeat
      cidx UI-PANE-EDITOR s" " s" " 0 is-md? add-ui-elem
      exit
    then
    TOK-STRING tok-is? 0= if s" INPUT expects a prompt string" ys-error then
    tok-addr tok-len str-dup { pa pu }
    next-token
    s" INTO" tok-kw? if next-token else TOK-COMMA s" ','" expect-tok then
    TOK-IDENT tok-is? 0= if s" Expected variable name in INPUT" ys-error then
    cidx UI-INPUT pa pu tok-addr tok-len 0 false add-ui-elem
    next-token expect-newline-or-eof
    exit
  then
  s" Unknown UI element in DISPLAY block" ys-error ;

: parse-display-elements { cidx -- }
  begin
    skip-newlines
    TOK-EOF tok-is? 0=
    s" CASE" tok-kw? 0= and
    s" END" tok-kw? 0= and
  while
    cidx parse-one-display-elem
  repeat ;

: parse-one-sidebar-case ( -- )
  next-token \ consume CASE
  TOK-STRING tok-is? 0= if s" Sidebar CASE expects a string label" ys-error then
  tok-addr tok-len add-sidebar-case { cidx }
  next-token
  s" AS" expect-kw
  s" LINK" expect-kw
  expect-newline-or-eof
  cidx parse-display-elements ;

: parse-for-sidebar ( -- )
  s" SIDEBAR" expect-kw
  s" WHERE" expect-kw
  TOK-COLON tok-is? if next-token then
  expect-newline-or-eof
  begin
    skip-newlines
    s" CASE" tok-kw?
  while
    parse-one-sidebar-case
    skip-newlines
    s" END" tok-kw? if
      next-token
      s" CASE" tok-kw? if
        next-token expect-newline-or-eof
      else s" SIDEBAR" tok-kw? s" FOR" tok-kw? or if
        next-token expect-newline-or-eof exit
      else
        s" Expected CASE or FOR after END" ys-error
      then then
    then
  repeat
  s" END" tok-kw? if
    next-token
    s" SIDEBAR" tok-kw? s" FOR" tok-kw? or if next-token then
    expect-newline-or-eof
  then ;

: parse-one-card-prop { card-idx -- }
  s" PULL" tok-kw? if
    parse-pull-from { sk sa su }
    expect-newline-or-eof
    sa su str-dup card-img-u card-idx cells + ! card-img-a card-idx cells + !
    last-pull-align-top? card-align-top card-idx cells + !
    exit
  then
  s" HEADING" tok-kw? if
    next-token
    TOK-STRING tok-is? 0= if s" HEADING expects a string" ys-error then
    tok-addr tok-len str-dup card-head-u card-idx cells + ! card-head-a card-idx cells + !
    next-token expect-newline-or-eof
    exit
  then
  s" BODY" tok-kw? if
    next-token
    TOK-STRING tok-is? 0= if s" BODY expects a string" ys-error then
    tok-addr tok-len str-dup card-body-u card-idx cells + ! card-body-a card-idx cells + !
    next-token expect-newline-or-eof
    exit
  then
  s" Unexpected property inside CARD block" ys-error ;

: parse-card-block ( -- card-idx )
  next-token \ consume CARD
  TOK-COLON tok-is? if next-token then
  expect-newline-or-eof
  add-card { cidx }
  begin
    skip-newlines
    s" PULL" tok-kw? s" HEADING" tok-kw? or s" BODY" tok-kw? or
  while
    cidx parse-one-card-prop
  repeat
  cidx ;

: parse-one-titlebar-case ( -- )
  next-token \ consume CASE
  TOK-STRING tok-is? 0= if s" Titlebar CASE expects a string label" ys-error then
  tok-addr tok-len str-dup { la lu }
  next-token
  s" AS" expect-kw
  s" BUTTON" expect-kw
  expect-newline-or-eof
  s" DISPLAY" expect-kw
  s" ONCLICK" expect-kw
  TOK-COLON tok-is? if next-token then
  expect-newline-or-eof
  skip-newlines
  s" CARD" tok-kw? if
    parse-card-block { cidx }
    la lu TB-ACT-CARD cidx s" " add-tb-item
  else s" SYSTEM" tok-kw? if
    next-token
    TOK-DOT s" '.'" expect-tok
    s" PRINT" tok-kw? if
      next-token
      TOK-DOT s" '.'" expect-tok
      s" DIALOG" expect-kw
      TOK-COMMA tok-is? if next-token then
      s" CURRENTPANE" expect-kw
      expect-newline-or-eof
      la lu TB-ACT-PRINT 0 s" " add-tb-item
    else s" SAVEAS" tok-kw? if
      next-token
      TOK-DOT s" '.'" expect-tok
      s" DIALOG" expect-kw
      TOK-COMMA tok-is? if next-token then
      s" CURRENTPANE" expect-kw
      expect-newline-or-eof
      la lu TB-ACT-SAVEAS 0 s" " add-tb-item
    else
      s" Expected PRINT.DIALOG or SAVEAS.DIALOG after SYSTEM." ys-error
    then then
  else s" NEW" tok-kw? if
    next-token
    TOK-DOT s" '.'" expect-tok
    s" WINDOW" expect-kw
    s" WITH" expect-kw
    TOK-STRING tok-is? 0= if s" NEW.WINDOW WITH expects a filename string" ys-error then
    tok-addr tok-len str-dup { wa wu }
    next-token expect-newline-or-eof
    la lu TB-ACT-NEW-WIN 0 wa wu add-tb-item
  else s" FONT" tok-kw? if
    next-token
    TOK-DOT s" '.'" expect-tok
    s" PICKER" expect-kw
    TOK-DOT s" '.'" expect-tok
    s" WINDOW" expect-kw
    TOK-COLON tok-is? if next-token then
    expect-newline-or-eof
    \ Parse optional IF TEXT IS SELECTED THEN ... END IF block inside FONT.PICKER.WINDOW:
    skip-newlines
    s" IF" tok-kw? if
      begin
        skip-newlines
        TOK-EOF tok-is? if s" Unexpected EOF inside FONT.PICKER.WINDOW" ys-error then
        s" END" tok-kw? 0=
      while
        next-token
      repeat
      s" END" expect-kw
      s" IF" expect-kw
      expect-newline-or-eof
    then
    la lu TB-ACT-FONT 0 s" " add-tb-item
  else s" CALL" tok-kw? if
    next-token
    TOK-IDENT tok-is? 0= if s" Expected SUB name" ys-error then
    tok-addr tok-len str-dup { sa su }
    next-token
    TOK-LPAREN tok-is? if next-token TOK-RPAREN s" ')'" expect-tok then
    expect-newline-or-eof
    la lu TB-ACT-SUB 0 sa su add-tb-item
  else
    s" Expected CARD:, SYSTEM.PRINT.DIALOG, NEW.WINDOW, FONT.PICKER.WINDOW, or CALL" ys-error
  then then then then then ;

: parse-for-titlebar ( -- )
  s" TITLEBAR" expect-kw
  s" WHERE" expect-kw
  TOK-COLON tok-is? if next-token then
  expect-newline-or-eof
  begin
    skip-newlines
    s" CASE" tok-kw?
  while
    parse-one-titlebar-case
    skip-newlines
    s" END" tok-kw? if
      next-token
      s" CASE" tok-kw? if
        next-token expect-newline-or-eof
      else s" TITLEBAR" tok-kw? s" FOR" tok-kw? or if
        next-token expect-newline-or-eof exit
      else
        s" Expected CASE or FOR after END" ys-error
      then then
    then
  repeat
  s" END" tok-kw? if
    next-token
    s" TITLEBAR" tok-kw? s" FOR" tok-kw? or if next-token then
    expect-newline-or-eof
  then ;

: parse-one-menubar-sub ( -- )
  next-token \ consume SUB
  TOK-STRING tok-is? 0= if s" MENUBAR SUB expects a string title" ys-error then
  tok-addr tok-len add-menu { midx }
  next-token expect-newline-or-eof
  begin
    skip-newlines
    s" DISPLAY" tok-kw?
  while
    next-token
    s" ITEM" tok-kw? if
      next-token
      TOK-STRING tok-is? 0= if s" DISPLAY ITEM expects a string" ys-error then
      tok-addr tok-len str-dup { la lu }
      next-token
      s" " { sa su }
      s" AND" tok-kw? if
        next-token s" ATTACH" expect-kw
        TOK-STRING tok-is? 0= if s" ATTACH expects a shortcut string" ys-error then
        tok-addr tok-len str-dup to su to sa
        next-token
      then
      midx MI-ITEM la lu sa su add-menu-item
      expect-newline-or-eof
    else s" DIVIDER" tok-kw? if
      next-token
      midx MI-DIVIDER s" " s" " add-menu-item
      expect-newline-or-eof
    else
      s" Expected ITEM or DIVIDER after DISPLAY in MENUBAR" ys-error
    then then
  repeat ;

: parse-for-menubar ( -- )
  s" MENUBAR" expect-kw
  s" WHERE" expect-kw
  TOK-COLON tok-is? if next-token then
  expect-newline-or-eof
  begin
    skip-newlines
    s" SUB" tok-kw?
  while
    parse-one-menubar-sub
    skip-newlines
    s" END" tok-kw? if
      next-token
      s" SUB" tok-kw? if
        next-token expect-newline-or-eof
      else s" MENUBAR" tok-kw? s" FOR" tok-kw? or if
        next-token expect-newline-or-eof exit
      else
        s" Expected SUB or FOR after END" ys-error
      then then
    then
  repeat
  s" END" tok-kw? if
    next-token
    s" MENUBAR" tok-kw? s" FOR" tok-kw? or if next-token then
    expect-newline-or-eof
  then ;

: parse-for-app-block ( -- )
  next-token \ consume FOR
  s" SIDEBAR"  tok-kw? if parse-for-sidebar  exit then
  s" TITLEBAR" tok-kw? if parse-for-titlebar exit then
  s" MENUBAR"  tok-kw? if parse-for-menubar  exit then
  s" Expected SIDEBAR, TITLEBAR, or MENUBAR after FOR" ys-error ;

\ ============================================================================
\ App-Mode Backend Statement Parser
\ ============================================================================

defer parse-app-bk-stmt

: parse-bk-store { pidx -- }
  next-token
  TOK-IDENT tok-is? 0= if s" Expected variable name" ys-error then
  tok-addr tok-len str-dup { vn vu }
  next-token
  s" AS" expect-kw
  parse-type-name { ty }
  s" " { ia iu }
  TOK-EQ tok-is? if
    next-token
    false capture-expr-until-eol-or-then to iu to ia
  then
  expect-newline-or-eof
  pidx -1 = if
    vn vu ty false ia iu add-app-var
  else
    pidx BKS-STORE vn vu ia iu ty add-bk-stmt
  then ;

: parse-bk-const ( -- )
  next-token
  TOK-IDENT tok-is? 0= if s" Expected constant name" ys-error then
  tok-addr tok-len str-dup { cn cu }
  next-token
  TOK-EQ s" '='" expect-tok
  false capture-expr-until-eol-or-then { ia iu }
  expect-newline-or-eof
  cn cu TY-INT true ia iu add-app-var ;

: parse-bk-if { pidx -- }
  next-token
  true capture-expr-until-eol-or-then { ca cu }
  s" THEN" expect-kw
  expect-newline-or-eof
  pidx BKS-IF s" " ca cu 0 add-bk-stmt
  begin
    skip-newlines
    s" ELSE" tok-kw? 0= s" END" tok-kw? 0= and
  while
    TOK-EOF tok-is? if s" Unexpected EOF in IF" ys-error then
    pidx parse-app-bk-stmt
  repeat
  s" ELSE" tok-kw? if
    next-token expect-newline-or-eof
    pidx BKS-ELSE s" " s" " 0 add-bk-stmt
    begin
      skip-newlines
      s" END" tok-kw? 0=
    while
      TOK-EOF tok-is? if s" Unexpected EOF in ELSE" ys-error then
      pidx parse-app-bk-stmt
    repeat
  then
  s" END" expect-kw s" IF" expect-kw expect-newline-or-eof
  pidx BKS-ENDIF s" " s" " 0 add-bk-stmt ;

: parse-bk-call { pidx -- }
  next-token
  TOK-IDENT tok-is? 0= if s" Expected SUB name" ys-error then
  tok-addr tok-len str-dup { fn fu }
  next-token
  false capture-expr-until-eol-or-then { aa au }
  expect-newline-or-eof
  pidx BKS-CALL fn fu aa au 0 add-bk-stmt ;

: parse-bk-ident { pidx -- }
  tok-addr tok-len str-dup { id ia }
  next-token
  TOK-EQ tok-is? if
    next-token
    false capture-expr-until-eol-or-then { ea eu }
    expect-newline-or-eof
    pidx BKS-ASSIGN id ia ea eu 0 add-bk-stmt
    exit
  then
  TOK-LPAREN tok-is? if
    false capture-expr-until-eol-or-then { aa au }
    expect-newline-or-eof
    pidx BKS-CALL id ia aa au 0 add-bk-stmt
    exit
  then
  s" Unexpected identifier in backend/module" ys-error ;

: parse-app-bk-stmt-impl { pidx -- }
  skip-newlines
  TOK-EOF tok-is? if exit then
  s" STORE"  tok-kw? if pidx parse-bk-store exit then
  s" CONST"  tok-kw? if parse-bk-const exit then
  s" PRINT"  tok-kw? if next-token false capture-expr-until-eol-or-then expect-newline-or-eof pidx BKS-PRINT  s" " 2swap 0 add-bk-stmt exit then
  s" RETURN" tok-kw? if next-token false capture-expr-until-eol-or-then expect-newline-or-eof pidx BKS-RETURN s" " 2swap 0 add-bk-stmt exit then
  s" IF"     tok-kw? if pidx parse-bk-if exit then
  s" CALL"   tok-kw? if pidx parse-bk-call exit then
  TOK-IDENT  tok-is? if pidx parse-bk-ident exit then
  s" Unexpected statement in backend/module" ys-error ;

' parse-app-bk-stmt-impl is parse-app-bk-stmt

: parse-app-sub-or-func { is-func? -- }
  next-token
  TOK-IDENT tok-is? 0= if s" Expected SUB/FUNC name" ys-error then
  tok-addr tok-len str-dup { name u }
  next-token
  name u TY-VOID add-bk-proc { pidx }
  TOK-LPAREN tok-is? if
    next-token
    TOK-RPAREN tok-is? 0= if
      begin
        TOK-IDENT tok-is? 0= if s" Expected parameter name" ys-error then
        tok-addr tok-len str-dup { pn pu }
        next-token
        s" AS" expect-kw
        parse-type-name { pty }
        pidx pn pu pty bk-proc-add-param
        TOK-COMMA tok-is?
      while
        next-token
      repeat
    then
    TOK-RPAREN s" ')'" expect-tok
  then
  is-func? if
    s" AS" expect-kw
    parse-type-name bp-ret-ty pidx cells + !
  then
  expect-newline-or-eof
  begin
    skip-newlines
    TOK-EOF tok-is? if s" Unexpected EOF inside SUB/FUNC" ys-error then
    s" END" tok-kw? 0=
  while
    pidx parse-app-bk-stmt
  repeat
  s" END" expect-kw
  is-func? if s" FUNC" expect-kw else s" SUB" expect-kw then
  expect-newline-or-eof ;

defer parse-app-file

: parse-app-import ( -- )
  next-token
  TOK-STRING tok-is? 0= if s" IMPORT expects string" ys-error then
  tok-addr tok-len str-dup { raw-a raw-u }
  raw-a raw-u resolve-import { pa pu }
  next-token expect-newline-or-eof
  pa pu already-imported? 0= if
    pa pu mark-imported
    src-buf src-len src-pos cur-file-addr cur-file-len cur-line
    tok-type tok-addr tok-len tok-num tok-line cur-win
    { sb sl sp cfa cfl cl tt ta tl tn tline prev-win }
    raw-a raw-u add-window to cur-win
    pa pu parse-app-file
    prev-win to cur-win
    sb to src-buf sl to src-len sp to src-pos
    cfa to cur-file-addr cfl to cur-file-len cl to cur-line
    tt to tok-type ta to tok-addr tl to tok-len tn to tok-num tline to tok-line
  then ;

: parse-app-file-impl ( addr u -- )
  load-source-file
  next-token
  begin
    skip-newlines
    TOK-EOF tok-is? 0=
  while
    s" IMPORT" tok-kw? if
      parse-app-import
    else s" SET" tok-kw? if
      parse-set-stmt
    else s" FOR" tok-kw? if
      parse-for-app-block
    else s" SUB" tok-kw? if
      false parse-app-sub-or-func
    else s" FUNC" tok-kw? if
      true parse-app-sub-or-func
    else
      -1 parse-app-bk-stmt
    then then then then then
  repeat ;

' parse-app-file-impl is parse-app-file
