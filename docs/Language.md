# Sprocket Script Language Specification
Version 3

Sprocket is an imperative, event-driven domain-specific language designed for programming automated systems on constructs within host environments. Programs are written and read by the host's editor first: they carry what it needs to find everything again, such as GUIDs and entity ids. They are also kept plain text, so a person can read one and repair it by hand when that is needed.

---

## 1. Execution Model and Terminology

* **Host:** The game or simulation engine executing the script. The host supplies block member definitions, resolves hardware bindings, and implements runtime execution mechanisms.
* **Construct:** The physical grid or entity assembly that the script runs upon. A Sprocket program belongs strictly to its own construct.
* **Block:** An individual addressable device or component located on a construct. Each block has a type and exposes members defined by the host.
* **Program:** A single script file executed on a construct, consisting of a version header, variable declarations, systems or system blueprints, and blueprint instances.

---

## 2. Lexical Structure and File Shape

### 2.1 EBNF Grammar

```ebnf
file         ::= version entry*
entry        ::= annotation? statement
statement    ::= head (value | keyword | operator)* newline
               | head (value | keyword | operator)* block
block        ::= newline? "{" newline entry* "}" newline
annotation   ::= description attributes? | attributes
description  ::= ("#" (" " line)? newline)+
attributes   ::= ("#@" " " identifier ":" " " value newline)+
```

### 2.2 Top-Level Ordering

Following the mandatory version declaration, a script file may contain:
1. File-level variable declarations (`let`).
2. Systems (`system`).
3. System blueprints (`system blueprint`).
4. Blueprint instances (`instance`).

**Ordering Rules:**
* A variable must be defined prior to any statement, system, or instance that references it.
* An instance must be declared strictly after the system blueprint it instantiates.
* Systems and system blueprints may otherwise appear in any order.

### 2.3 Statement Boundaries and Formatting

* **Line Termination:** Statements are terminated strictly by a newline character. There are no statement continuation operators, line-joining characters, or semicolons.
* **Header Exception:** The clauses of a `system` or `system blueprint` header each stand on their own line.
* **Brace Placement:** The opening brace `{` of a block may appear either at the end of the statement line or on a new line immediately beneath it.
* **Statement Heads:** The head of a statement is an unquoted identifier, a quoted name, or a language keyword.
* **Case Sensitivity:** Identifiers and keywords are strictly case-sensitive (`run` and `Run` are distinct tokens).
* **Keywords:** The language has reserved keywords and contextual keywords.
  * **Reserved:** `system`, `blueprint`, `instance`, `sequence`, `slot`, `type`, `let`, `required`, `optional`, `if`, `else`, `then`, `call`, `run`, `stop`, `set`, `wait`, `await`, `when`, `whenever`, `every`, `is` and `not`. A name spelled like one is always quoted: an action named `every` is written `'every'`.
  * **Contextual:** Every other word the grammar uses, such as `of`, `as`, `to`, `on`, `expects`, `all` or `installed`, is a keyword only where its construct expects it, and a name anywhere else. It is quoted only where it stands at that place.
  * A quoted name is never read as a keyword.

---

## 3. Annotations

Annotations attach structured and unstructured metadata directly to the statement immediately below them. An annotation cannot stand alone.

```sprocket
# The call button, by the airlock's inner door.
#
# Pressing it cycles the airlock from whichever side is open.
#@ short: "Call"
#@ count: 14
optional slot button expects signal
```

* **Structure:** An annotation consists of an optional human-readable description followed by optional machine-readable attributes. The description must always precede attributes.
* **Description:** One or more lines beginning with `#`. Used for documentation.
* **Attributes:** Prefixed by `#@ <identifier>: <value>`. Attributes attach arbitrary key-value metadata to the statement. Attribute values may use any valid Sprocket literal type (such as integers, text, or flags).
* **Uniqueness:** Attribute identifiers must be unique per statement; repeating the same attribute key on a single statement is a syntax error.

---

## 4. Value Types and Literals

| Value Type | Syntax Example | Definition and Rules |
| :--- | :--- | :--- |
| **Name** | `inner`, `'Airlock System'` | Begins with an ASCII letter, followed by letters, digits, and underscores. Quoted if containing spaces or special characters. Escape embedded quotes by doubling: `'Mal''s airlock'`. |
| **Qualified Name** | `MalTek.Airlock`, `'Corp Inc.'.'Air System'` | Identifiers joined by the `.` operator. Segment identity is preserved (`'a.b'.c` is distinct from `a.'b.c'`). Whitespace around the dot is ignored. |
| **Text** | `"Airlock Inner Door"` | Enclosed in double quotes. Doubled double-quotes escape quotes inside text: `"the ""inner"" door"`. Line breaks are written as `&br;` and literal ampersands as `&amp;`. Any value can be used where text is expected, and is converted to text (§4.4). |
| **Integer** | `60`, `74857693847562934` | 64-bit signed whole integer. |
| **Real** | `0.25`, `1E-05` | Floating-point value, denoted by a decimal point or an exponent. An integer may substitute for a real where accepted. |
| **Duration** | `600t`, `2s`, `1.5s` | Token pairing a numeric scalar with a unit suffix: `t` (game ticks) or `s` (seconds, where `1s = 60t`). Seconds can have fractional parts and round to the nearest whole tick (`0.25s` = 15t, `0.01s` = 1t). |
| **Flag** | `off`, `on` | The two choices of the built-in type `flag`, in that order, resolved as any choice is (§9.2). The language's truth value: `on` is true and `off` is false. Comparisons give a flag, and `if`, `when`, `not`, `and` and `or` take one. |
| **Choice** | `inside`, `side(inside)`, `gearbox.door_status(closed)` | A choice of a type the system declares (§9.1) or of a host type (§5.2). Written bare, or with its type as a kind (§4.3). |
| **Color** | `#FF8800`, `#FF8800CC` | Hexadecimal color literal (RGB or RGBA). |
| **Vector** | `(3 0 -2)` | Three space-separated integers or reals enclosed in parentheses. No operator stands between them: `(3 + 4)` is an expression (§4.4). |
| **List** | `[ 1, "two", three ]` | Comma-separated elements in square brackets. May nest lists and vectors: `[ 7, [ (0 2 -1), (3 0 0) ] ]`. |
| **Block** | `block 'Door/LargeBlockDoor' [ … ]` | Concrete hardware block binding descriptor. |
| **Setting** | `'Open angle'`, `setting('Open angle')` | Stands in for a literal wherever the language takes one: the value of the named setting (§8), which each instance supplies. The setting's type must suit the place, as a literal there would. |
| **Expression** | `10 + setting(Margin)` | A value worked out, when it is used, from literals, settings, states and readings (§4.4). |
| **Missing** | `missing`, `integer(missing)` | A part not given yet (§4.5). |

### 4.1 Identifiers vs. IDs (References)

Any entity possessing both an ID and a name (such as a sequence or a system blueprint) can be referenced by either:
* **By ID:** A bare integer or quoted GUID (e.g., `run 2`, `instance 1 of "3f2a9c1e-7b4d-4e8a-9f61-2c5d8e0b7a43"`). References written as IDs survive renames.
* **By Name:** An identifier or quoted name (e.g., `run 'Cycle'`, `instance 1 of MalTek.Airlock`). If the target is renamed, references using the name must be updated.
* **Numeric Disambiguation:** A sequence explicitly named `"2"` must be quoted as `'2'`; a bare `2` is always parsed as sequence ID 2.

### 4.2 Namespaces

Every name in a program lives in the same world: its slots, types, states, sequences and settings, and the host's own members and types. Two things with the same name collide. A type and a sequence both named `cycle` leave `cycle` meaning either.

A name is written bare wherever that means one thing, and with more detail where it could mean more. A name that could mean more than one thing as written is an error. There are two kinds of detail, and they combine:

* **A namespace**, with a dot: `gearbox.close`. The host's members and types belong to its namespaces.
* **A kind** (§4.3): `sequence(cycle)`, `side(inside)`.

`closed`, `door_status(closed)` and `gearbox.door_status(closed)` are the same choice, each written with more detail than the one before.

* Each part of a qualified name is judged on its own, so any part spelled like a reserved keyword is quoted: `gearbox.'every'`.

### 4.3 Kinds

`<kind>(<thing>)` says what kind of thing `<thing>` is. A kind is a built-in type (`flag`, `text`, `integer`, `real`, `duration`, `color`, `vector`, `list`), a type the system declares (§9.1), a host type (§5.2), a block type, written `block_type(Door)`, or a kind of thing a program names: `slot`, `type`, `state`, `setting` or `sequence`.

```sprocket
run sequence(cycle)          # the sequence, where a type is also called cycle
let home = side(outside)
if setting('Outer light') == on then { ... }
```

* A kind only chooses among what `<thing>` could already be, and never turns one thing into another. `real(4)` is the real 4, as `4` already stands for a real; `text(4)` is an error, as `4` is never text.
* A kind is written like a function call, and is told from one by its name. A function always belongs to a host's namespace, so a function whose name is also a kind's is written with it: `gearbox.side(1)`.
* A kind may itself have a kind: `type(side)(inside)` is a choice of the type `side` where a slot is also called `side`.

### 4.4 Expressions

```sprocket
set gearbox.ride_height on [ pad ] to (sum gearbox.fill on [ tanks ] * 10) + setting(Margin)
call gearbox.show_text("Pressure: " + average gearbox.pressure on [ vents ]) on [ panel ]
wait setting(Delay) * 2
```

* An expression stands wherever a literal does, and its type must suit the place as a literal's would.
* **Operands:** literals, settings, states, and readings.
* **Readings:** `<member>[(<arguments>)] on [ <names> ]` reads the value of one block; naming more than one block is an error. A member that takes options is given them in parentheses, and each may be an expression. `sum`, `average`, `min` or `max` before it combines the values of every block named. Over no blocks, `sum` is 0; the others have no value, and the step fails. `any` or `all` before it, with a comparison after it, compares the value of each block named and gives a flag: whether the comparison holds on any of them, or on all of them. Over no blocks, `any` is `off` and `all` is `on`.
* **Operators**, binding tightest first: `-` and `not` before an operand; `*` and `/`; `+` and `-`; the comparisons; `and`; `or`. Parentheses group. A `-` written against its number, as in `(3 0 -2)`, is part of the number.
* **Comparisons** give a flag. `==` and `!=` compare two values of one type; `<`, `<=`, `>` and `>=` compare integers, reals and durations. Comparisons do not chain: `a < b < c` is an error.
* **Flags:** `not`, `and` and `or` take flags and give a flag. `and` and `or` evaluate their right side only where the left side does not already decide the result.
* **Functions**, on numbers:
  * `abs(<a>)`, `min(<a>, <b>, ...)`, `max(<a>, <b>, ...)` and `clamp(<a>, <low>, <high>)` give an integer where every argument is an integer, and a real otherwise. `clamp` fails the step where `<low>` is above `<high>`.
  * `sign(<a>)` gives the integer -1, 0 or 1.
  * `round(<a>, <decimals>)` rounds to that many decimals. The decimals are an integer literal: `0` gives an integer, more give a real. `floor(<a>)` and `ceil(<a>)` give the integer at or below, and at or above, `<a>`.
  * `sqrt(<a>)`, `pow(<a>, <b>)`, `exp(<a>)`, `log(<a>)` (natural) and `log10(<a>)` give a real.
  * `sin(<a>)`, `cos(<a>)` and `tan(<a>)` take an angle in degrees. `asin(<a>)`, `acos(<a>)`, `atan(<a>)` and `atan2(<y>, <x>)` give one in degrees. All of them give a real.
  * A function whose result is no number fails the step, as dividing by zero does: the square root or logarithm of a negative number, `asin` or `acos` outside -1 to 1, a result too large to hold.
  * Rounding, by `round`, `format` or anywhere else, takes a value halfway between two to the one further from zero: `round(2.5, 0)` is `3`, `round(-2.5, 0)` is `-3`.
* **Numbers:** an integer with a real gives a real; `/` always gives a real. Dividing by zero fails the step.
* **Text:** `+` with text on either side joins the two, converting the other side to text. Any value used where text is expected is converted the same way: `call gearbox.show_text(Count) on [ panel ]` shows the state's number. `format(<a>, <decimals>)` gives the number `<a>` as text with exactly that many decimals: `format(3, 2)` is `"3.00"`. The decimals are an integer literal, as `round`'s are.
* **Durations:** `+` and `-` between durations; `*` and `/` by a number.
* An expression is evaluated whenever its value is needed: each time its step is reached, and on each check of its `when` or `every`.

### 4.5 Missing Parts

```sprocket
call gearbox.rotate_to(missing, 2) on [ hinge ]
set missing on [ lamp ] to on
wait missing * 2
let count = integer(missing)
whenever missing then run missing
```

* `missing` stands for a part of a statement not given yet, where a value, an operand, a member, a signal, a state or a sequence is written. Where no type is known, as in a state's starting value, it is written with its type as a kind: `integer(missing)`.
* A statement holding `missing` is an error. `missing` exists only so that unfinished work is stored, and shown where it stands until the part is given; such a statement is never carried out.
* `missing` is a contextual keyword (§2.3): a name spelled `missing` is quoted only where one of those parts stands, as in `set 'missing' to 3`.

---

## 5. Host Integration

The host engine supplies runtime members and types beyond the core language grammar. The examples in this document are written for a host with a namespace called `gearbox` for its members and types.

### 5.1 Block Members

Every member exposed by a host on a block is an **action**, a **value**, a **function**, or a **signal**:

1. **Action:** An operation executed via `call`. May declare parameters.
2. **Value:** A block property read via `if` or `when`, and mutated via `set` if writable by the host. `set` on a value the host offers only to be read is an error.
3. **Function:** A parameterized reader evaluated like a value. Must take at least one argument.
4. **Signal:** An asynchronous event emitted by a block (e.g., `gearbox.closes`). Functions may also return signals, named by where they are sent from: a place the host offers, such as a position on a block's toolbar, or a thing of a host type. Used with `whenever` or bound to signal slots.

#### Member Semantics and Validation
* Invoking a non-existent member, or using a member as the wrong kind (e.g., calling `call` on a value, or `set` on a function), is an error.
* An action and a value on the same block may share the same ID. The statement head (`call` vs. `set`/read) disambiguates them.
* **Arguments:** Supplied in comma-separated parentheses immediately following the member identifier: `gearbox.rotate_to(0, 90, 2)`.
  * Parentheses are written **only** when arguments are present. Writing empty parentheses `()` is a syntax error.
  * Argument counts and types must match the member's parameter signature. Supplying incompatible types or an integer exceeding parameter limits is an error.
  * A parameter may take slots. Its argument is a list of slot names in square brackets: `call gearbox.move_items([ cargo ], "Ingot/Iron", 100) on [ output ]`. The parameter's signature says what the slots must hold, blocks or things of a host type.
  * A setting or an expression may stand in for an argument, as for any literal (§4): `call gearbox.rotate_to(setting('Open angle') + 10, 2) on [ hinge ]`.
* **Return Types:** Values and functions return a flag, integer, real, text, color, or a choice of a host type.

### 5.2 Host Types

A host may provide non-block object types associated with a block (such as an LCD text surface).

A host may also provide types of choices, such as `gearbox.door_status`. A value of one is a choice (§4), and a setting or a state may hold one.
* Host types are namespaced: `gearbox.screen`.
* Returned by host functions: `gearbox.get_screen(1) on [ board ]` is the first screen of the block `board`.
* Entities of a host type expose members defined by the host for that type:
  ```sprocket
  call gearbox.'show text'("Docked") on [ status ]
  ```
  where `status` holds screens. A member the host does not provide for that type is an error.
* Which types a host provides, which functions return each, and which members each has, is the host's to say.

### 5.3 Namespaces the Host Lacks

A host may gain namespaces as it runs, such as one for each extension it loads, and may lack a namespace a program names. A program naming a member, signal or type in a namespace the host lacks reads as written. Such a member is not offered (§5.1) until the host has its namespace.

---

## 6. Version Header

The first statement of every program must declare the language format version:

```sprocket
sprocket <format> [alpha <draft>]
```

* `<format>`: Major format integer. Increments only when a change would break existing programs outright.
* `alpha <draft>`: Indicates an unfinished development format (e.g., `sprocket 1 alpha 18`). The draft goes up for every change to the language: a change that makes an existing program read differently or not at all, and every addition, so that a build refuses a program from a draft it does not know rather than misread it.
* **Precedence:** A finalized format omitting `alpha` is strictly higher and later than all of its drafts:
  ```
  sprocket 1 alpha 1  <  sprocket 1 alpha 18  <  sprocket 1  <  sprocket 2 alpha 1  <  sprocket 2
  ```

---

## 7. Systems and System Blueprints

### 7.1 Architecture

* **System (`system`):** Encapsulates a singleton automation unit consisting of sequences, watchers, clocks, triggers, states, and types. It runs directly against file-level variables on the construct.
* **System Blueprint (`system blueprint`):** An abstract, reusable template defined against abstract **slots** rather than concrete blocks. It can be instantiated multiple times via `instance` declarations and serves as the exportable/shareable unit of automation.
* Everything said of a system below holds for a system blueprint, except where it says otherwise.

### 7.2 Header Specification

```sprocket
system "<guid>" as <namespace>.<name>
[changed "<iso>"]
{
    <types>
    <states>
    <triggers, watchers and clocks>
    <groups>
    <sequences>
}

system blueprint "<guid>" as <namespace>.<name>
[changed "<iso>"]
[from blueprint "<guid>" "<iso>"]
{
    <slots>
    <types>
    <states>
    <triggers, watchers and clocks>
    <groups>
    <sequences>
}
```

* **Clauses:** Each header clause must stand on its own line.
* **GUID:** A permanent, immutable unique identifier generated at creation.
* **Namespace and Name:** Human-readable display identifiers. They may be modified by users, and multiple systems may share the same name.
* **`changed "<iso>"`:** When the system was last edited, which tells two versions of a system apart. Quoted ISO 8601 in any of its spellings (e.g., `"2026-09-14T19:02:11Z"`); a time with no zone is UTC. Metadata with no runtime effect.
* **`from blueprint "<guid>" "<iso>"`:** Metadata on a system blueprint naming the stored blueprint it was made from, by that blueprint's GUID, and the version of it, by its `changed`, that it was made from or last brought up to date with. A blueprint as it is stored carries none. Has no runtime effect.
* **Clause Order:** `changed` and `from blueprint` may appear in either order, but at most once each.

---

## 8. Slots (System Blueprints)

Slots define the hardware dependencies that a construct must supply to instantiate a blueprint. Only a system blueprint has slots, and everything else in it refers to a slot by its name.

```sprocket
required slot inner expects Door
required slot hangar expects 'AirtightHangarDoor/LargeBlockAirtightHangarDoor'
optional slot lamp expects LightingBlock
optional slot button expects signal
optional slot display expects gearbox.screen
optional slot generic
optional slot 'Open angle' expects real = 45
required slot mode expects side
```

* **Cardinality:** Must be declared as either `required` or `optional`. An instance may leave an optional slot unassigned. Leaving a required slot unassigned marks the instance as missing that slot.
* **Expectation (`expects`):**
  * **Game Type:** A game type id with the `MyObjectBuilder_` prefix dropped (e.g., `LightingBlock`, `Door`). Takes every block of that type and of every type the game builds on it, so `LightingBlock` takes interior lights and spotlights alike. Where the system also declares a type of that name, it is written `block_type(Door)`.
  * **Exact Subtype:** A quoted name `'Type/Subtype'`, taking that one exact block.
  * **`signal`:** For slots bound to functions returning signals.
  * **Host Type:** A qualified host type of things a block has (e.g., `gearbox.screen`), for slots answered by functions that return one. `optional slot output expects gearbox.inventory`, answered by `gearbox.get_inventory(2) on [ refinery ]`, holds that inventory of the block.
  * **Omitted:** A slot declared with no `expects` clause accepts any block.
  * **Value:** A built-in value type (`flag`, `text`, `integer`, `real`, `duration`, `color`), a type the system declares (§9.1), or a host type of choices (§5.2), such as `gearbox.door_status`. The slot is a **setting**: each instance answers it with one value of that type instead of blocks.
* When a slot is populated from multiple blocks, it expects the nearest common ancestor type shared by all assigned blocks.
* **Settings:** An `optional` setting gives a default after `=`, a literal of its type: `optional slot 'Open angle' expects real = 45`. An instance that leaves it unassigned uses the default. A `required` setting gives none, and every instance must answer it. An optional setting without a default, or a required one with a default, is an error.

---

## 9. Types, Choices, and States

### 9.1 Declared Types

Systems and system blueprints can declare custom enumerated types:

```sprocket
type side = inside | outside
type stage = idle | 'cycling in' | 'cycling out'
```

* **Syntax:** `type <name> = <choice> | <choice> ...`
* A declared type must contain at least two choices; duplicate choices within the same type are prohibited.
* Choice names follow identifier rules and may be quoted. Two distinct types may share identically named choices.
* **Reserved Words:** Built-in type names (`flag`, `text`, `integer`, `real`, `duration`, `color`, `vector`, `list`, `block`) cannot be used as type names. They may, however, be used as state names or choice names.

### 9.2 Choice Resolution

* Choices can be written bare (`inside`) or with their type as a kind (`side(inside)`), and a host type's choices with its namespace too (`gearbox.door_status(closed)`).
* Where the type a value must have is known, a bare choice is looked for among that type's choices alone. A name that could also mean anything else the program names, such as a state, a setting or a slot, is ambiguous whatever its type.
* Where no type is known, as in a state's starting value, a bare choice that more than one type has is an error, and is written with its type:
  ```sprocket
  type valve = open | shut
  type hatch = open | shut

  let intake = valve(open)  # `open` alone is an ambiguous error
  ```
* Wherever the type a value must have is known, a choice may also be written as its position in that type, a whole number counted from `0`: with `type valve = open | shut`, `0` is `open` and `1` is `shut`. A number with no choice at that position is an error. The choice's own name is the recommended form.

### 9.3 States

A state is a persistent, mutable memory cell scoped to an instance of a system or blueprint.

```sprocket
let where = inside
let home = side(outside)
let cycling = off
let count = 0
let label = "Idle"
```

* **Declaration:** `let <name> = <value>`. The starting value is mandatory.
* **Typing:** The state's type is inferred entirely from its initial value; a type is never written in the declaration. It must be a flag (`on` or `off`), an integer, a real, a text, a duration, or a choice of a declared type or of a host type: `let door = gearbox.door_status(closed)`. Other types are an error. A whole number starts an integer state; `real(0)` or `0.0` starts a real one.
* **Values:** A state is only ever given a value of its own type, or an integer where it holds a real.
* **Scoping:** States must be declared after their associated types and before any statement referencing them.
* **Names:** Within a single system, no two things of the same kind share a name, except sequences, which are told apart by their numbers (§4.1). Things of different kinds may share one (§4.2). In a plain system, a state cannot share a name with a file-level variable. Names in other systems do not count.
* **Referencing:** States are referenced by name (without block brackets `[]`, `any`, or `all`). They are mutated via `set`, queried via `if`, and watched via `when`.

---

## 10. Reactive Automation (Triggers, Watchers, Clocks)

Triggers, watchers, and clocks react to asynchronous conditions and run or stop a sequence (`run` or `stop`). They have no identifiers.

* A trigger whose signal or member is in a namespace the host lacks (§5.3) never fires, and is not an error. It waits for the namespace.

### 10.1 Signal Triggers (`whenever`)

```sprocket
whenever 'call pressed' then run 1
whenever gearbox.closes on [ inner ] then run 2
whenever gearbox.closes on [ inner, outer ] then run 2
```

* Executes its target step every time the specified signal is fired.
* Signals may be bound to variables, slots expecting signals, or declared in-place.
* When multiple blocks are specified, the trigger fires whenever the signal originates from **any** block in the set.

### 10.2 Block Watchers (`when`)

```sprocket
when all gearbox.status on [ inner, outer ] == closed then run 3
when any gearbox.filled on [ vent ] == on every 30t then run 4
when sum gearbox.amount("Ingot/Iron") on [ cargo ] >= 1000 then run 6
when average gearbox.fill on [ tank1, tank2 ] < 0.25 then run 7
```

* **Syntax:** `when <aggregation> <member> on [ <names> ] <comparison> <value> [every <duration>] then <step>`
* **Edge-Triggered:** Executes its target step at the instant the condition transitions from false to true. It does not fire again until the condition evaluates to false and transitions back to true.
* **Aggregations:**
  * `any`: The condition holding on any single block triggers execution. Each block transitioning to true fires independently.
  * `all`: The condition must hold across all specified blocks. Fires once when the final block satisfies the condition.
  * `sum`: Numeric values are summed across all blocks and compared once. Valid only on integers and reals.
  * `average`: Numeric values are averaged across all blocks and compared once. Valid only on integers and reals.
  * `min` and `max`: The lowest or highest value across all blocks, compared once. Valid only on integers and reals.
  * **No blocks:** Over an empty set, `sum` is 0, `any` is false and `all` is true. `average`, `min` and `max` have no value, and the step fails.
* **Polling Interval (`every`):** Sets the evaluation frequency. Defaults to `10t` if omitted. Hosts that provide push event updates for member changes may evaluate immediately, bypassing the poll timer.

### 10.3 State Watchers (`when`)

```sprocket
when where == outside then run 2
```

* **Syntax:** `when <state> <comparison> <value> then <step>`
* Fires when an explicit `set <state>` step causes the comparison to become true, and not again until it stops holding. Comparing two states, it fires when either is set that way.
* Evaluated per instance. Takes no `every` clause.
* Does **not** fire for starting values assigned during initial declaration.

### 10.4 Periodic Clocks (`every`)

```sprocket
every 600t stop 3
```

* **Syntax:** `every <duration> <step>`
* Fires the target step periodically at fixed time intervals.

### 10.5 Expression Watchers

```sprocket
when average gearbox.fill on [ tanks ] < setting(Low) or alarm == on then run 7
```

* **Syntax:** `when <expression> [every <duration>] then <step>`, where the expression gives a flag (§4.4). The watchers in §10.2 and §10.3 are expressions of this kind.
* Fires when the expression becomes true, and not again until it has been false.
* Checked on its `every` and on the host's updates for the blocks it reads, as a block watcher is, and whenever a state it reads is set. `every` is written only where the expression reads a block.
* An `any` that is the whole expression fires for each block, as in §10.2. Inside a larger expression it is one flag.
* An expression that reads neither a block nor a state is an error.

---

## 11. Sequences and Control Flow

### 11.1 Sequence Structure

```sprocket
sequence 1 as Cycle {
    call gearbox.close on [ inner ]
    await
    call gearbox.open on [ outer ]
}
```

* **Identification:** Defined by a numeric ID (`sequence <n>`) scoped to the system. The number remains stable across imports, exports, and renames.
* **Naming:** May declare an optional name (`as <name>`).
* **Concurrency:** Steps execute sequentially. An asynchronous action or sequence execution starts immediately, allowing the script to proceed to the next statement without blocking unless paused by `await` or `wait`.
* `await`, `wait`, `if` and `abort` belong to sequences alone.
* **Groups (`exclusive group`, `preemptive group`):** Only one sequence of a group runs at a time in an instance. If one of them is running and another is started, then:
  * in an `exclusive` group, the new start is rejected;
  * in a `preemptive` group, the running sequence is stopped, as `stop` does, before the new one runs. If the stopped sequence has a `finally`, the new one waits for it to end.

  A system declares a group with `exclusive group <name>` or `preemptive group <name>`, and a sequence joins one with `sequence <n> [as <name>] in <group> { ... }`. A sequence is in at most one group. A group's name is an identifier or a quoted name, compared exactly, and shares no namespace with anything else. A sequence naming a group the system does not declare is an error.

```sprocket
preemptive group Drilling

sequence 2 as 'Shallow Drill' in Drilling {
    wait 1s
}
```

### 11.2 Steps

| Step Statement | Semantics |
| :--- | :--- |
| `call <member>[(<args>)] on [ <names> ]` | Invokes an action on all blocks identified by `<names>`. |
| `set <member> on [ <names> ] to <value>` | Assigns a writable host block property. Where an id names both an action and a value, `set` always means the value. |
| `set <state> to <value>` | Updates a system state within the current instance. Value must be of the state's type (§9.3), or another state holding that type or, where it holds a real, an integer. |
| `run <sequence>` | Starts a sequence of the same system asynchronously. Does nothing if the sequence is already running. If another sequence in its group is running, does nothing in an `exclusive` group, and stops it first in a `preemptive` one (§11.1). Self-recursion or cyclical invocation chains produce an error. |
| `stop <sequence>` | Halts a sequence of the same system if running. A sequence can stop itself, terminating execution immediately. |
| `abort [saying <text>] [as <level>]` | Ends the sequence it is in, at once. `saying` gives the reason the sequence shows, as written. `as` says how it shows: `note`, the default; `warning`; or `problem`, which also switches off the installation it ran on, with the reason. |
| `await` | Blocks the sequence until all actions and sequences started above it in the current sequence have completed. |
| `wait <duration>` | Pauses sequence execution for the specified duration (e.g., `wait 60t`). |

### 11.3 Block Targets (`[ <names> ]`)

* The bracketed list after a member indicates variable names or slot names.
* Target names are resolved and deduplicated into a unique set of the things they hold: physical blocks, or things of a host type, so two screens of one block are two things.
* The operation is performed on every thing in the set once, regardless of how many names refer to it.

### 11.4 Step Disabling (`//`)

Within sequences, prefixing a step with `//` (following indentation) disables it:

```sprocket
sequence 1 as Cycle {
    call gearbox.close on [ inner ]
    await
    // call gearbox.open on [ outer ]
    wait 60t
}
```

* Disabled steps are fully validated by the parser but perform no runtime operation.
* Only steps inside sequences can be switched off using `//`.

### 11.5 Failure and Cleanup (`catch`, `finally`)

```sprocket
sequence 2 as Deploy {
    set busy to on
    call gearbox.extend on [ piston ]
    await
    catch {
        call gearbox.retract on [ piston ]
    }
    finally {
        set busy to off
    }
}
```

* **Placement:** At most one `catch` and one `finally`, each optional, last in the sequence's own body, `catch` first. Never inside an `if`.
* `catch` runs when the sequence fails: a fault that ends the run, or an `abort` as `warning` or `problem`. An `abort` as `note`, a `stop`, and switching the installation off end the run without failing it.
* `finally` runs whenever the run ends, after `catch` where that ran, switching off included. While it runs, the sequence counts as running; `stop` ends it at once.
* Both hold any steps, `wait` and `await` included. A failure inside a `catch` or `finally` is a fault, as if no `catch` were written; neither runs again.

---

## 12. Conditional Branching (`if`)

### 12.1 Condition on Blocks

```sprocket
if all gearbox.pressurized on [ vent ] == on then {
    call gearbox.open on [ outer ]
}
else if any gearbox.status on [ inner ] == open then {
    call gearbox.close on [ inner ]
}
else {
    call gearbox.close on [ inner, outer ]
}
```

* **Syntax:** `if <aggregation> <member> on [ <names> ] <comparison> <value> then { ... }`. The member is tested once, when the step is reached.
* **Branches:** An `else if` after the closing brace is tested in turn where nothing before it held; an `else` runs where nothing held, comes last, and only once. The sequence then carries on after the whole `if`. The statements between the braces are steps like any other, an `if` among them.
* **Comparisons:**
  * `==` and `!=`: Evaluated across all types.
  * `<`, `>`, `<=`, `>=`: Valid only on integers and reals.
* **Aggregations:** Uses `any`, `all`, `sum`, `average`, `min`, or `max` under the same evaluation rules as `when`.
* **Disabling:** Placing `//` before an `if` statement disables the entire conditional block, including all subsequent `else if` and `else` branches. A step inside can be switched off on its own.

### 12.2 Condition on States

```sprocket
if where == inside then {
    call gearbox.close on [ inner ]
}
else if where == outside then {
    call gearbox.open on [ outer ]
}
```

* **Syntax:** `if <state or setting> <comparison> <value> then { ... }`
* Evaluates equality (`==` or `!=`) against a value of the state's type, or another state of that type; a state holding an integer, a real or a duration is also compared with `<`, `<=`, `>` and `>=`. Comparing with a value of another type is an error.
* A setting is tested the same way, on the instance's value: `if setting('Outer light') == on then { ... }`.
* Block conditions and state conditions may be freely mixed within the same `if / else if / else` chain.

### 12.3 Condition on the Host

```sprocket
if gearbox.lifts is installed then {
    call gearbox.lifts.raise on [ pad ]
}
else {
    call gearbox.open on [ hatch ]
}
```

* **Syntax:** `if <namespace> is installed then { ... }`, or `is not installed`.
* Decided when the program is bound to its construct, not when the step is reached, and again whenever the host gains or loses that namespace.
* Members in that namespace, inside a branch taken only while it is installed, are no error where the host lacks it.
* Combines with `else if` and `else` as any other condition does.

### 12.4 Condition as an Expression

```sprocket
if all gearbox.pressurized on [ vent ] == on and not cycling then { ... }
```

* **Syntax:** `if <expression> then { ... }`, where the expression gives a flag (§4.4). The conditions in §12.1 and §12.2 are expressions of this kind.
* The expression is evaluated once, when the step is reached.

---

## 13. Construct Definition: Variables and Instances

### 13.1 Variables (`let`)

File-level variables assign names to hardware blocks or construct-level signals:

```sprocket
let door1 = block 'Door/LargeBlockDoor' [ 74857693847562934, [ (3 0 -2) ], "Airlock Inner Door" ]
let button = gearbox.toolbar(1, 1, 4) on [ panel1 ]
```

* Defined once at the file level before any system or instance references them.
* Globally visible across all systems and instances in the file.
* A `let` inside a system's body declares a state instead (see 9.3).

### 13.2 Block Descriptors (`block`)

```sprocket
block '<Type/Subtype>' [ <keys> ]
```

* Quoted string defines the block's type and subtype.
* **Re-identification Keys:** The bracketed list holds the ways to find the block again, in the order they are tried; the first that finds a block decides. The language does not read them, and a host may write whatever it recognizes its own blocks by, for example:
  1. **Entity ID:** 64-bit integer.
  2. **Cell Position:** A list of cells: the cell of each mechanical joint crossed from the grid the program runs on, then the block's own cell on its grid: `[ (3 0 -2) ]` or `[ (0 2 -1), (1 0 0) ]`.
  3. **Terminal Name:** Quoted game display name (`"Airlock Inner Door"`).

### 13.3 Blueprint Instances (`instance`)

An instance binds concrete blocks and signals on the construct to the abstract slots of a system blueprint. A system blueprint may have any number of instances, each on blocks of its own:

```sprocket
instance 1 of MalTek.Airlock as 'Port Airlock' {
    inner = [ door1 ]
    hangar = [ door2, door3 ]
    button = [ gearbox.toolbar(1, 1, 4) on [ panel1 ] ]
}
```

* **Identification:** Designated by a numeric ID (`instance <n> of <blueprint>`) and an optional name (`as '<name>'`).
* **Slot Assignment (`<slot> = [ <answers> ]`, `<setting> = <value>`):**
  * Populated by variables, inline host functions returning host types, or signals.
  * A slot may receive multiple answers. For a slot expecting `signal`, supplying multiple answers indicates that a signal from **any** of the answers triggers the associated automation.
  * Leaving a `required` slot unassigned marks the instance as missing that slot.
  * A setting is answered with one value of its type, written as a value, not a list: `'Open angle' = 85`.
