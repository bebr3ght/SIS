# STOLAS // SPIDER OS — Spider Clan Exo-Suit Terminal Localization (en-US)

## Branding & Hardware Rail
ninja-ui-brand-title = SPIDER CLAN // OS
ninja-ui-brand-os = STOLAS-4 // MODULAR SHELL

ninja-ui-tab-matrix = [01] NEURAL MATRIX
ninja-ui-tab-telemetry = [02] EXO-TELEMETRY
ninja-ui-tab-codex = [03] CYBER-DECK

## Reactor & Power Bus
ninja-ui-reactor-label = REACTOR
ninja-ui-voltage-stable = BATTERY: NOMINAL
ninja-ui-voltage-drain = ACTIVE DRAIN
ninja-ui-voltage-crit = CRITICAL CHARGE
ninja-ui-voltage-none = NO BATTERY

## Real Power Trace & Operational Event Log
ninja-ui-feed-header = DRAW & EVENT LOG
ninja-ui-log-connected = TERMINAL CONNECTED
ninja-ui-log-recall = EXEC: KATANA RECALL
ninja-ui-log-emp = EXEC: EMP DISCHARGE
ninja-ui-log-low-power = ALERT: CELL CHARGE < 20%
ninja-ui-log-suit-disabled = SUIT CIRCUIT LOCKOUT
ninja-ui-log-cloak-on = PHASE CLOAK: ON
ninja-ui-log-cloak-off = PHASE CLOAK: OFF
ninja-ui-log-gloves-on = GLOVES: LINKED
ninja-ui-log-gloves-off = GLOVES: OFFLINE
ninja-ui-log-katana-bound = KATANA BOUND
ninja-ui-log-mod-installed = INSTALLED: { $mod }
ninja-ui-log-autodust = AUTO-DUST: { $mode }
ninja-ui-log-autosmoke-on = AUTO-SMOKE: ON
ninja-ui-log-autosmoke-off = AUTO-SMOKE: OFF

## Top Workspace Bus
ninja-ui-header-stance = PATH // { $stance }
ninja-ui-stance-ghost = GHOST
ninja-ui-stance-serpent = SERPENT
ninja-ui-stance-steel = STEEL

ninja-ui-link-suit-ok = [SUIT: OK]
ninja-ui-link-suit-disabled = [LOCK: { $sec }s]
ninja-ui-link-gloves-link = [GLOVES: LINK]
ninja-ui-link-gloves-off = [GLOVES: OFF]
ninja-ui-link-gloves-none = [GLOVES: NONE]
ninja-ui-link-katana-bound = [KATANA: BOUND]
ninja-ui-link-katana-out = [KATANA: OUT-PVS]
ninja-ui-link-katana-none = [KATANA: NONE]

## Boot Overlay
ninja-ui-boot-title = SPIDER CLAN // LINK SEQUENCE
ninja-ui-boot-1 = INITIALIZING EXO-CHASSIS KERNEL...
ninja-ui-boot-2 = MOUNTING CARBON NANO-WEAVE LAYER
ninja-ui-boot-3 = VERIFYING POWER CELL MATRIX
ninja-ui-boot-4 = SYNCING BIOMETRIC TELEMETRY
ninja-ui-boot-5 = LOADING 5-TIER MODULE BUS
ninja-ui-boot-6 = BINDING CORE ARMAMENT
ninja-ui-boot-7 = NEURALINK READY
ninja-ui-boot-progress = CALIBRATING // { $pct }%
ninja-ui-boot-done = SYNCHRONIZATION COMPLETE
ninja-ui-boot-skip = [LMB / ENTER] SKIP CALIBRATION

## Module [01] 5-Tier Module Matrix (15 modules: 5 Ranks x 3 Paths)
ninja-ui-style-ghost = GHOST
ninja-ui-style-serpent = SERPENT
ninja-ui-style-steel = STEEL

ninja-ui-inspector-heading = MODULE INSPECTOR
ninja-ui-inspector-rank-tag = { $path } · RANK { $rank }
ninja-ui-mod-quota = INSTALLED: { $cur } / { $max }

ninja-ui-mod-status-installed = INSTALLED
ninja-ui-mod-status-locked = TIER LOCKED
ninja-ui-mod-status-phase = PHASE { $phase }
ninja-ui-mod-status-available = AVAILABLE

ninja-ui-mod-install-btn = INSTALL MODULE
ninja-ui-mod-btn-confirm = CONFIRM (PERMANENT)
ninja-ui-mod-btn-installed = ACTIVE ON EXO-SUIT
ninja-ui-mod-btn-locked = ANOTHER TIER MODULE CHOSEN
ninja-ui-mod-btn-phase = AVAILABLE IN PHASE { $phase }

ninja-ui-mod-autosmoke-on = AUTO-SMOKE: ON
ninja-ui-mod-autosmoke-off = AUTO-SMOKE: OFF
ninja-ui-mod-cloak-heat = CLOAK HEAT: { $heat }%

## Module Catalog 1..15 (Tier I..V x Ghost/Serpent/Steel)
ninja-ui-mod-1-short = Smoke Screen
ninja-ui-mod-1-title = SMOKE SCREEN
ninja-ui-mod-1-cost = 45 J (auto: 12 J)
ninja-ui-mod-1-cd = CD: 3s
ninja-ui-mod-1-desc = Deploys a dense tactical smoke cloud around the wearer. Automatic mode discharges a smaller stealth cloud whenever phase cloaking activates.

ninja-ui-mod-2-short = Jōhyō
ninja-ui-mod-2-title = INTEGRATED JŌHYŌ
ninja-ui-mod-2-cost = 20 J
ninja-ui-mod-2-cd = CD: 5s
ninja-ui-mod-2-desc = Fires a chained energy kunai up to 7 tiles away, yanking the nearest target toward the operative and briefly knocking them down.

ninja-ui-mod-3-short = Shurikens
ninja-ui-mod-3-title = ENERGY SHURIKENS
ninja-ui-mod-3-cost = 14.4 J
ninja-ui-mod-3-cd = CD: 0.5s
ninja-ui-mod-3-desc = Unlocks gauntlet fabrication of energy throwing stars inflicting stamina and burn damage at range.

ninja-ui-mod-4-short = Invisibility
ninja-ui-mod-4-title = PHASE INVISIBILITY
ninja-ui-mod-4-cost = 3.6 W
ninja-ui-mod-4-cd = CD: 5s
ninja-ui-mod-4-desc = Unlocks suit phase cloaking. Sustained cloaking accumulates thermal heat; above 60% heat sparks reveal your silhouette. Disengage cloak to cool down.

ninja-ui-mod-5-short = Cocktail
ninja-ui-mod-5-title = HEALING COCKTAIL
ninja-ui-mod-5-cost = 3 charges
ninja-ui-mod-5-cd = CD: 4s
ninja-ui-mod-5-desc = Injects 12u of Chiyurizine nanomedicine rapidly healing brute, burn, toxin, suffocation, and bloodloss damage. WARNING: fatal cellular overdose above 30u.

ninja-ui-mod-6-short = Adrenaline
ninja-ui-mod-6-title = ADRENALINE SURGE
ninja-ui-mod-6-cost = 2 charges · 30 J
ninja-ui-mod-6-cd = CD: 10s
ninja-ui-mod-6-desc = Injects 15u of combat adrenaline dramatically boosting movement speed and purging stuns/knockdowns at moderate toxic burden.

ninja-ui-mod-7-short = Clones
ninja-ui-mod-7-title = ENERGY CLONES
ninja-ui-mod-7-cost = 160 J
ninja-ui-mod-7-cd = CD: 8s
ninja-ui-mod-7-desc = [PHASE 2] Projects autonomous holographic decoys (20s duration) that aggressively engage hostiles.

ninja-ui-mod-8-short = Teleport
ninja-ui-mod-8-title = EMERGENCY TELEPORT
ninja-ui-mod-8-cost = 60 J
ninja-ui-mod-8-cd = CD: 3s
ninja-ui-mod-8-desc = [PHASE 2] Blinks wearer to a random safe nearby tile, usable even while critical or incapacitated.

ninja-ui-mod-9-short = EMP Burst
ninja-ui-mod-9-title = ELECTROMAGNETIC BURST
ninja-ui-mod-9-cost = 300 J
ninja-ui-mod-9-cd = CD: 4s
ninja-ui-mod-9-desc = Unlocks the dorsal EMP emitter discharging a 6-tile electromagnetic pulse against electronics, cameras, and power cells while shielding the suit.

ninja-ui-mod-10-short = Chameleon
ninja-ui-mod-10-title = CHAMELEON DISGUISE
ninja-ui-mod-10-cost = Low drain
ninja-ui-mod-10-cd = CD: 5s
ninja-ui-mod-10-desc = [PHASE 2] Imitates scanned crew appearance and voice while generating a fragile holographic ID card.

ninja-ui-mod-11-short = Caltrops
ninja-ui-mod-11-title = ELECTRO-CALTROPS
ninja-ui-mod-11-cost = 55 J
ninja-ui-mod-11-cd = CD: 1s
ninja-ui-mod-11-desc = [PHASE 2] Drops 3 electrified caltrops behind the operative to damage and trip pursuers; synergizes with auto-smoke.

ninja-ui-mod-12-short = Energy Net
ninja-ui-mod-12-title = ENERGY NET
ninja-ui-mod-12-cost = 150 J
ninja-ui-mod-12-cd = CD: 6s
ninja-ui-mod-12-desc = [PHASE 2] Launches a containment energy net ensnaring the target for up to 20s unless destroyed.

ninja-ui-mod-13-short = Spirit Form
ninja-ui-mod-13-title = SPIRIT FORM
ninja-ui-mod-13-cost = 2% cell / s
ninja-ui-mod-13-cd = CD: 25s
ninja-ui-mod-13-desc = [PHASE 3] Phases out collision physics to walk directly through station walls while rapidly draining cell power.

ninja-ui-mod-14-short = 2nd Chance
ninja-ui-mod-14-title = SECOND CHANCE
ninja-ui-mod-14-cost = Passive
ninja-ui-mod-14-cd = 1x / round
ninja-ui-mod-14-desc = [PHASE 3] One-time contingency revival & emergency blink triggered upon suffering lethal trauma.

ninja-ui-mod-15-short = Widow Art
ninja-ui-mod-15-title = CREEPING WIDOW MARTIAL ART
ninja-ui-mod-15-cost = Focus
ninja-ui-mod-15-cd = Stance
ninja-ui-mod-15-desc = [PHASE 3] Grants 50% katana projectile deflection and 3 focus techniques: Energy Tornado, Palm Strike, and Wrist Disarm.

## Module [02] Exo-Telemetry, Status Readout & Auto-dust
ninja-ui-schem-heading = EXO-SUIT SCHEMATIC
ninja-ui-schem-visor = VISOR / NEUROLINK
ninja-ui-schem-reactor = REACTOR / CLOAK
ninja-ui-schem-gloves = HACK GAUNTLETS
ninja-ui-schem-katana = KATANA ANCHOR
ninja-ui-schem-no-cell = NO CELL

ninja-ui-tel-energy = CELL CHARGE
ninja-ui-tel-energy-val = { $pct }% ({ $cur } / { $max } J)
ninja-ui-tel-draw = BUS POWER
ninja-ui-tel-draw-val = { $rate } W
ninja-ui-tel-cloak = PHASE CLOAK
ninja-ui-tel-cloak-on = ACTIVE
ninja-ui-tel-cloak-off = STANDBY
ninja-ui-tel-visibility = VISIBILITY
ninja-ui-tel-gloves = CYBER GLOVES
ninja-ui-tel-katana = ENERGY KATANA
ninja-ui-tel-emp-calc = EMP CAPACITY
ninja-ui-tel-emp-val = { $count } pulse(s) · { $range } tiles ({ $cost } J)
ninja-ui-tel-recall-calc = RECALL RANGE
ninja-ui-tel-recall-val = up to { $tiles } tiles ({ $cost } J/tile)
ninja-ui-tel-suit-disabled = LOCKOUT: { $sec }s
ninja-ui-tel-graph-title = CHARGE HISTORY (40 SAMPLES)

ninja-ui-bio-heading = STATUS READOUT (COMMON)
ninja-ui-bio-alive = NOMINAL
ninja-ui-bio-crit = CRITICAL
ninja-ui-bio-dead = DECEASED
ninja-ui-bio-state = { $state } · DMG: { $total }
ninja-ui-bio-breakdown = BRT:{ $brute } · BRN:{ $burn } · TOX:{ $tox } · AIR:{ $air }

ninja-ui-autodust-heading = AUTO-DUST (COMMON)
ninja-ui-autodust-off = OFF
ninja-ui-autodust-crit = CRIT
ninja-ui-autodust-death = DEATH

ninja-ui-act-recall-title = QUANTUM KATANA RECALL
ninja-ui-act-recall-sub = { $cost } J/tile
ninja-ui-act-emp-title = EMERGENCY EMP DISCHARGE
ninja-ui-act-emp-sub = { $cost } J · { $range } tiles

ninja-ui-act-state-ready = READY TO FIRE
ninja-ui-act-state-cooldown = COOLDOWN { $sec }s
ninja-ui-act-state-no-charge = LOW CHARGE
ninja-ui-act-state-unlinked = MODULE REQUIRED
ninja-ui-act-state-disabled = LOCKOUT { $sec }s

## Module [03] Cyber-Deck & Intrusion Codex
ninja-ui-codex-heading = INTRUSION PROTOCOLS
ninja-ui-codex-sim-label = CIRCUIT SIMULATOR
ninja-ui-codex-dossier-heading = TACTICAL DOSSIER
ninja-ui-codex-tag = { $code }

ninja-ui-prt-1-code = PRT-01
ninja-ui-prt-1-title = PHASE CLOAK
ninja-ui-prt-1-summary = Optical cloaking lattice with thermal buildup during extended stealth operation.
ninja-ui-prt-1-stats = Drain: 3.6 W|Cooldown: 5s|Sparks above 60%
ninja-ui-prt-1-dossier = [PROTOCOL PRT-01 // PHASE CLOAK]
    Unlocked via the Rank II Ghost Invisibility module.
    • Power Profile: continuous 3.6 W drain from the suit power cell.
    • Thermal Buildup: prolonged cloaking accumulates heat up to 100%, emitting visible sparks above 60% until deactivated to cool.

ninja-ui-prt-2-code = PRT-02
ninja-ui-prt-2-title = POWER SIPHON
ninja-ui-prt-2-summary = Direct high-voltage power extraction from station APCs, substations, and SMES.
ninja-ui-prt-2-stats = Siphons APC & SMES|Cycle: 1.0s|Requires gloves
ninja-ui-prt-2-dossier = [PROTOCOL PRT-02 // POWER EXTRACTION]
    Shunts suit gloves onto station power nodes (APCs, substations, SMES).
    • Siphon Cycle: 1.0s extraction tick converting grid energy directly into the suit cell.
    • Link Condition: suit equipped and cyber-gloves toggled active.

ninja-ui-prt-3-code = PRT-03
ninja-ui-prt-3-title = KATANA RECALL
ninja-ui-prt-3-summary = Instantaneous spatial blade recall and buffered phase-dash strikes.
ninja-ui-prt-3-stats = Recall: 3.6 J/tile|Cooldown: 1s|Dash: 3 charges
ninja-ui-prt-3-dossier = [PROTOCOL PRT-03 // QUANTUM ANCHOR]
    Common module always available once the Energy Katana is bound.
    • Recall Cost: draws 3.6 J per tile traversed (1s cooldown).
    • Blade Dash: 3 buffered dash charges recharging every 20s.

ninja-ui-prt-4-code = PRT-04
ninja-ui-prt-4-title = CYBER INTRUSION
ninja-ui-prt-4-summary = Subverts airlock bolts, comms consoles, security terminals, and R&D servers.
ninja-ui-prt-4-stats = Zero cell drain|Airlock: 0.8s|Console: 20s
ninja-ui-prt-4-dossier = [PROTOCOL PRT-04 // CYBER INTRUSION]
    Uses active gloves with an empty hand to inject override keys at zero cell drain.
    • Airlocks: 0.8s override opens and unbolts doors.
    • Consoles & R&D (20s): steals technologies, calls threats, or triggers mass arrest.

ninja-ui-prt-5-code = PRT-05
ninja-ui-prt-5-title = EMP STRIKE
ninja-ui-prt-5-summary = Chest coil electromagnetic pulse disabling electronics across a 6-tile radius.
ninja-ui-prt-5-stats = Cost: 300 J|Radius: 6 tiles|Disable: 60s
ninja-ui-prt-5-dossier = [PROTOCOL PRT-05 // IMPULSE DISCHARGE]
    Unlocked via the Rank III Steel EMP Burst module.
    • Tactical Effect: disables cameras, APCs, headsets, and electronics for 60s while draining up to 100 kJ per battery in 6 tiles.

ninja-ui-prt-6-code = PRT-06
ninja-ui-prt-6-title = SPIDER CHARGE
ninja-ui-prt-6-summary = Heavy Spider Clan shaped demolition charge with irreversible arming cycle.
ninja-ui-prt-6-stats = Plant: 5s|Timer: 5-60s|Cannot disarm
ninja-ui-prt-6-dossier = [PROTOCOL PRT-06 // DEMOLITION CHARGE]
    Plants onto walls or windows within 10 tiles of the target over 5s and cannot be disarmed once affixed.
    • Detonation: 5-60s timer triggers a breach explosion.
