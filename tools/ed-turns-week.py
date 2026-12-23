"""Take turns against the game's 6-day week: for each set size n and days per turn L (in order), how many of the
week's snow days (one weekday of six) fall inside a Christmas turn, for every place Christmas can have in the set
and every weekday the snow can be. Prints per (n, L): the share of snow days kept, as min..max over those cases,
and whether some case never snows at all."""
from fractions import Fraction

WEEK = 6
for n in (2, 3, 4):
    for L in range(1, 8):
        cycle = n * L * WEEK  # a whole number of both cycles
        shares = []
        for c in range(n):          # Christmas's place in the set
            for w in range(WEEK):   # the snow weekday's place in the week
                snow = sum(1 for d in range(cycle) if d % WEEK == w)
                kept = sum(1 for d in range(cycle) if d % WEEK == w and (d // L) % n == c)
                shares.append(Fraction(kept, snow))
        lo, hi = min(shares), max(shares)
        never = sum(1 for s in shares if s == 0)
        print(f"set of {n}, {L} day(s) a turn: snow days kept {float(lo):.0%}..{float(hi):.0%}"
              f"{'' if lo == hi else ''}; cases with no snow ever: {never} of {len(shares)}")
    print()
