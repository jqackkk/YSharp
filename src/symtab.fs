\ Y# Compiler - Symbol Table & String Literal Pool
\ Written in ANS Forth / Gforth

0 constant TY-VOID
1 constant TY-INT
2 constant TY-STR

0 constant SYM-VAR
1 constant SYM-CONST

\ ============================================================================
\ Global Variables & Constants
\ ============================================================================

256 constant max-globals
create g-name-addr max-globals cells allot
create g-name-len  max-globals cells allot
create g-type      max-globals cells allot
create g-kind      max-globals cells allot
create g-const-val max-globals cells allot
0 value g-count

: find-global { addr u -- idx | -1 }
  g-count 0 ?do
    g-name-addr i cells + @
    g-name-len  i cells + @
    addr u str-eq-ci? if i unloop exit then
  loop
  -1 ;

: add-global { addr u ty kind cval -- idx }
  addr u find-global dup -1 <> if
    nip nip nip nip nip exit
  then drop
  g-count max-globals >= if s" Too many global variables" ys-error then
  addr u str-dup { a2 u2 }
  g-count { idx }
  a2   g-name-addr idx cells + !
  u2   g-name-len  idx cells + !
  ty   g-type      idx cells + !
  kind g-kind      idx cells + !
  cval g-const-val idx cells + !
  g-count 1+ to g-count
  idx ;

\ ============================================================================
\ Local Variables & Parameters (per SUB/FUNC)
\ ============================================================================

64 constant max-locals
create l-name-addr max-locals cells allot
create l-name-len  max-locals cells allot
create l-type      max-locals cells allot
create l-offset    max-locals cells allot  \ negative offset from fp (x29)
0 value l-count
0 value in-proc?
0 value proc-ret-type
0 value proc-end-label
0 value local-stack-bytes

: reset-locals ( -- )
  0 to l-count
  0 to local-stack-bytes ;

: find-local { addr u -- idx | -1 }
  in-proc? 0= if -1 exit then
  l-count 0 ?do
    l-name-addr i cells + @
    l-name-len  i cells + @
    addr u str-eq-ci? if i unloop exit then
  loop
  -1 ;

: add-local { addr u ty -- idx }
  addr u find-local -1 <> if
    s" Duplicate local variable or parameter: " addr u s+ ys-error
  then
  l-count max-locals >= if s" Too many local variables" ys-error then
  addr u str-dup { a2 u2 }
  l-count { idx }
  local-stack-bytes 8 + to local-stack-bytes
  a2  l-name-addr idx cells + !
  u2  l-name-len  idx cells + !
  ty  l-type      idx cells + !
  local-stack-bytes negate l-offset idx cells + !
  l-count 1+ to l-count
  idx ;

\ ============================================================================
\ Subroutines & Functions (SUB / FUNC)
\ ============================================================================

128 constant max-procs
8   constant max-params
create p-name-addr max-procs cells allot
create p-name-len  max-procs cells allot
create p-ret-type  max-procs cells allot
create p-param-cnt max-procs cells allot
create p-param-ty  max-procs max-params * cells allot
0 value p-count

: find-proc { addr u -- idx | -1 }
  p-count 0 ?do
    p-name-addr i cells + @
    p-name-len  i cells + @
    addr u str-eq-ci? if i unloop exit then
  loop
  -1 ;

: add-proc { addr u ret-ty -- idx }
  addr u find-proc -1 <> if
    s" Duplicate SUB/FUNC definition: " addr u s+ ys-error
  then
  p-count max-procs >= if s" Too many SUB/FUNC definitions" ys-error then
  addr u str-dup { a2 u2 }
  p-count { idx }
  a2     p-name-addr idx cells + !
  u2     p-name-len  idx cells + !
  ret-ty p-ret-type  idx cells + !
  0      p-param-cnt idx cells + !
  p-count 1+ to p-count
  idx ;

: proc-add-param { pidx ty -- }
  p-param-cnt pidx cells + @ { cnt }
  cnt max-params >= if s" Too many parameters (max 8)" ys-error then
  ty p-param-ty pidx max-params * cnt + cells + !
  cnt 1+ p-param-cnt pidx cells + ! ;

: proc-param-type ( pidx param-i -- ty )
  swap max-params * + cells p-param-ty + @ ;

\ ============================================================================
\ String Literal Pool
\ ============================================================================

512 constant max-strings
create s-addr max-strings cells allot
create s-len  max-strings cells allot
0 value s-count

: intern-string { addr u -- id }
  s-count 0 ?do
    s-addr i cells + @
    s-len  i cells + @
    addr u str-eq? if i unloop exit then
  loop
  s-count max-strings >= if s" Too many string literals" ys-error then
  addr u str-dup { a2 u2 }
  s-count { id }
  a2 s-addr id cells + !
  u2 s-len  id cells + !
  s-count 1+ to s-count
  id ;
