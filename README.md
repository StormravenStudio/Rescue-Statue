# Rescue Statue

A RimWorld 1.7 mod. A tree-of-life statue (brown at first, turning silver, then
gold-lined and jade-swirled as you upgrade it) that pulls your downed people to
safety. When a colonist, slave or colony animal goes down anywhere on the map,
the statue can teleport them to its base, either automatically when they're
critically hurt, or when you pick them. It has limited charges that slowly
recharge, and upgrades in silver, gold and jade give more charges and faster
recharging. It only moves them: a doctor still has to treat them. One per map.

See [docs/PRD.md](docs/PRD.md) for the full scope.

Status: in development.

## Requirements

- RimWorld 1.7
- [Harmony](https://steamcommunity.com/workshop/filedetails/?id=2009463077) (hard dependency)
- Ideology is optional: slaves are only rescued when the DLC is active.

## What it does

- Auto mode: every so often the statue checks the map and rescues anyone
  critically hurt (25% health or less by default, adjustable from 5% to 50% with
  the gauge button on each statue, or bleeding out soon). Manual mode: you
  pick who to rescue with the statue's Rescue button.
- Slaves (with Ideology) and colony animals each have a toggle for auto mode; colonists are always rescued.
- Pawns land on a free, walkable cell next to the statue. If the statue is
  walled in, nobody is rescued and no charge is spent.
- Charges recharge over time. Upgrades (silver, gold, jade) are delivered to the
  statue by your colonists and give more charges and a shorter cooldown.
- Made at the sculptor's table. Only one statue per map; you can pack it up and
  move it, and it keeps its state.

## Building

```
dotnet build Source/RescueStatue.csproj
```

The assembly goes to `Assemblies/`. Tests (Pickle) are built separately; see
`specs/001-rescue-statue/quickstart.md`.

## Credits

Built with the help of Claude (Anthropic).
