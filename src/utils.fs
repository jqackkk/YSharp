\ Y# Compiler - Utilities, String Helpers, Output & Error Handling
\ Written in ANS Forth / Gforth

\ ============================================================================
\ Output Assembly File Helpers
\ ============================================================================

0 value out-fd

: open-out-file ( addr u -- )
  w/o create-file throw to out-fd ;

: close-out-file ( -- )
  out-fd ?dup if close-file throw 0 to out-fd then ;

: emit-str ( addr u -- )
  out-fd write-file throw ;

: emit-nl ( -- )
  s\" \n" emit-str ;

: emit-line ( addr u -- )
  emit-str emit-nl ;

: emit-char ( c -- )
  pad c! pad 1 emit-str ;

: emit-num ( n -- )
  s>d tuck dabs <# #s rot sign #> emit-str ;

0 value label-counter

: new-label ( -- id )
  label-counter 1+ dup to label-counter ;

: emit-lbl-name ( id -- )
  s" .L" emit-str emit-num ;

: emit-lbl-def ( id -- )
  emit-lbl-name s" :" emit-line ;

\ ============================================================================
\ String Helpers
\ ============================================================================

: upchar ( c -- c' )
  dup [char] a >= over [char] z <= and if 32 - then ;

: str-eq? ( a1 u1 a2 u2 -- flag )
  compare 0= ;

: str-eq-ci? ( a1 u1 a2 u2 -- flag )
  rot over <> if 2drop drop false exit then
  0 ?do
    over i + c@ upchar
    over i + c@ upchar
    <> if 2drop false unloop exit then
  loop
  2drop true ;

\ Clean string duplication and concatenation using Gforth locals
: str-dup ( addr u -- addr2 u )
  dup 0= if drop 0 0 exit then
  dup allocate throw   ( addr u addr2 )
  dup >r               ( addr u addr2 ) ( R: addr2 )
  swap dup >r          ( addr addr2 u ) ( R: addr2 u )
  cmove                ( -- )
  r> r> swap ;         ( addr2 u )

: s+ { a1 u1 a2 u2 -- a3 u3 }
  u1 u2 + allocate throw { dst }
  a1 dst u1 cmove
  a2 dst u1 + u2 cmove
  dst u1 u2 + ;

: s-upper { addr u -- addr2 u }
  u allocate throw { dst }
  u 0 ?do
    addr i + c@ upchar dst i + c!
  loop
  dst u ;

: file-exists? ( addr u -- flag )
  r/o open-file if drop false else close-file drop true then ;

: path-dirname { addr u -- dir-addr dir-u }
  u 0 ?do
    u 1- i - { idx }
    addr idx + c@ [char] / = if
      addr idx 1+ unloop exit
    then
  loop
  s" " ;

\ ============================================================================
\ Source Location & Error Reporting
\ ============================================================================

0 value cur-file-addr
0 value cur-file-len
1 value cur-line

: set-cur-file ( addr u -- )
  str-dup to cur-file-len to cur-file-addr
  1 to cur-line ;

: ys-error ( addr u -- )
  stderr >r
  cur-file-addr cur-file-len type ." :" cur-line 0 .r ." : Y# error: " type cr
  r> drop
  1 (bye) ;

\ ============================================================================
\ Import Tracking (Include-Once Guard)
\ ============================================================================

64 constant max-imports
create import-addrs max-imports cells allot
create import-lens  max-imports cells allot
0 value import-count

: already-imported? { addr u -- flag }
  import-count 0 ?do
    import-addrs i cells + @
    import-lens  i cells + @
    addr u str-eq? if true unloop exit then
  loop
  false ;

: mark-imported { addr u -- }
  import-count max-imports >= if s" Too many IMPORT files" ys-error then
  addr u str-dup { a2 u2 }
  a2 import-addrs import-count cells + !
  u2 import-lens  import-count cells + !
  import-count 1+ to import-count ;

: resolve-import { addr u -- addr2 u2 }
  cur-file-addr cur-file-len path-dirname addr u s+ { candidate cu }
  candidate cu file-exists? if candidate cu exit then
  addr u file-exists? if addr u str-dup exit then
  s" Cannot find imported module: " addr u s+ ys-error ;
