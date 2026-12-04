\ Y# Compiler - Lexer / Tokenizer
\ Written in ANS Forth / Gforth

\ Token types
0  constant TOK-EOF
1  constant TOK-NEWLINE
2  constant TOK-IDENT
3  constant TOK-INT
4  constant TOK-STRING
5  constant TOK-PLUS
6  constant TOK-MINUS
7  constant TOK-STAR
8  constant TOK-SLASH
9  constant TOK-PERCENT
10 constant TOK-EQ
11 constant TOK-NEQ
12 constant TOK-LT
13 constant TOK-GT
14 constant TOK-LE
15 constant TOK-GE
16 constant TOK-LPAREN
17 constant TOK-RPAREN
18 constant TOK-COMMA
19 constant TOK-COLON
20 constant TOK-DOT

\ Current source buffer state
0 value src-buf
0 value src-len
0 value src-pos

\ Current token state
0 value tok-type
0 value tok-addr
0 value tok-len
0 value tok-num
1 value tok-line

: load-source-file { addr u -- }
  addr u slurp-file to src-len to src-buf
  0 to src-pos
  addr u set-cur-file
  1 to tok-line ;

: peek-char ( -- c | -1 )
  src-pos src-len < if
    src-buf src-pos + c@
  else
    -1
  then ;

: peek-next-char ( -- c | -1 )
  src-pos 1+ src-len < if
    src-buf src-pos + 1+ c@
  else
    -1
  then ;

: advance-char ( -- )
  peek-char 10 = if cur-line 1+ to cur-line then
  src-pos 1+ to src-pos ;

: is-alpha? ( c -- flag )
  dup [char] a >= over [char] z <= and
  over [char] A >= rot [char] Z <= and or ;

: is-digit? ( c -- flag )
  dup [char] 0 >= swap [char] 9 <= and ;

: is-ident-start? ( c -- flag )
  dup is-alpha? swap [char] _ = or ;

: is-ident-char? ( c -- flag )
  dup is-ident-start? over is-digit? or swap [char] _ = or ;

: skip-line-comment ( -- )
  begin
    peek-char dup -1 <> swap 10 <> and
  while
    advance-char
  repeat ;

: skip-spaces ( -- )
  begin
    peek-char { c }
    c 32 = c 9 = or c 13 = or
  while
    advance-char
  repeat ;

create str-scratch 4096 allot
0 value str-scratch-len

: lex-string ( -- )
  advance-char \ skip opening "
  0 to str-scratch-len
  begin
    peek-char dup -1 = if drop s" Unterminated string literal" ys-error then
    dup [char] " <>
  while
    dup 10 = if drop s" Unterminated string literal before newline" ys-error then
    dup [char] \ = if
      drop advance-char
      peek-char { esc }
      esc -1 = if s" Unterminated escape in string" ys-error then
      esc [char] n = if 10
      else esc [char] t = if 9
      else esc [char] r = if 13
      else esc
      then then then
      str-scratch str-scratch-len + c!
      str-scratch-len 1+ to str-scratch-len
      advance-char
    else
      str-scratch str-scratch-len + c!
      str-scratch-len 1+ to str-scratch-len
      advance-char
    then
  repeat
  drop advance-char \ skip closing "
  str-scratch str-scratch-len str-dup to tok-len to tok-addr
  TOK-STRING to tok-type ;

: lex-number ( -- )
  src-buf src-pos + { start }
  0 { val }
  begin
    peek-char dup is-digit?
  while
    [char] 0 - val 10 * + to val
    advance-char
  repeat
  drop
  start to tok-addr
  src-buf src-pos + start - to tok-len
  val to tok-num
  TOK-INT to tok-type ;

: lex-ident ( -- )
  src-buf src-pos + { start }
  begin
    peek-char dup -1 <> if is-ident-char? else drop false then
  while
    advance-char
  repeat
  start to tok-addr
  src-buf src-pos + start - to tok-len
  TOK-IDENT to tok-type ;

: next-token ( -- )
  begin
    skip-spaces
    peek-char { c }
    c [char] ' = if
      skip-line-comment
      false
    else c [char] | = if
      skip-line-comment
      false
    else c [char] / = peek-next-char [char] / = and if
      skip-line-comment
      false
    else
      true
    then then then
  until

  cur-line to tok-line
  peek-char { c }
  c -1 = if TOK-EOF to tok-type 0 to tok-len exit then
  c 10 = if advance-char TOK-NEWLINE to tok-type 0 to tok-len exit then
  c [char] " = if lex-string exit then
  c is-digit? if lex-number exit then
  c is-ident-start? if lex-ident exit then

  \ Operators and punctuation
  c [char] + = if advance-char TOK-PLUS to tok-type exit then
  c [char] - = if advance-char TOK-MINUS to tok-type exit then
  c [char] * = if advance-char TOK-STAR to tok-type exit then
  c [char] / = if advance-char TOK-SLASH to tok-type exit then
  c [char] % = if advance-char TOK-PERCENT to tok-type exit then
  c [char] ( = if advance-char TOK-LPAREN to tok-type exit then
  c [char] ) = if advance-char TOK-RPAREN to tok-type exit then
  c [char] , = if advance-char TOK-COMMA to tok-type exit then
  c [char] : = if advance-char TOK-COLON to tok-type exit then
  c [char] . = if advance-char TOK-DOT   to tok-type exit then
  c [char] = = if advance-char TOK-EQ to tok-type exit then

  c [char] < = if
    advance-char
    peek-char [char] = = if advance-char TOK-LE to tok-type exit then
    peek-char [char] > = if advance-char TOK-NEQ to tok-type exit then
    TOK-LT to tok-type exit
  then

  c [char] > = if
    advance-char
    peek-char [char] = = if advance-char TOK-GE to tok-type exit then
    TOK-GT to tok-type exit
  then

  c [char] ! = peek-next-char [char] = = and if
    advance-char advance-char TOK-NEQ to tok-type exit
  then

  s" Unexpected character in source" ys-error ;

\ Token matching helpers
: tok-is? ( type -- flag )
  tok-type = ;

: tok-kw? ( addr u -- flag )
  tok-type TOK-IDENT = if
    tok-addr tok-len 2swap str-eq-ci?
  else
    2drop false
  then ;

: skip-newlines ( -- )
  begin tok-type TOK-NEWLINE = while next-token repeat ;

: expect-newline-or-eof ( -- )
  tok-type TOK-NEWLINE = tok-type TOK-EOF = or 0= if
    s" Expected end of line" ys-error
  then
  skip-newlines ;

: expect-kw ( addr u -- )
  2dup tok-kw? 0= if
    s" Expected keyword: " 2swap s+ ys-error
  then
  2drop next-token ;

: expect-tok ( type addr u -- )
  rot tok-type <> if
    s" Expected " 2swap s+ ys-error
  then
  2drop next-token ;

: read-rest-of-path ( -- addr u )
  \ Called when current token is TOK-SLASH ('/') for an unquoted path like /Applications
  0 to str-scratch-len
  [char] / str-scratch c!
  1 to str-scratch-len
  begin
    peek-char { ch }
    ch -1 <> ch 32 <> and ch 9 <> and ch 10 <> and ch 13 <> and
    ch [char] | <> and ch [char] ' <> and
  while
    ch str-scratch str-scratch-len + c!
    str-scratch-len 1+ to str-scratch-len
    advance-char
  repeat
  str-scratch str-scratch-len str-dup
  next-token ;
