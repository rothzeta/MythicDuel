# MythicDuel fixture

`package.json` loads the `duel` setup from `duel.json`. Both seats use
`fixture-mirror`, a 12-card Deck with three copies of each basic Being, and
three Shrines with 10 Vitality each. The initial deal uses the authored Deck
order. When Draw exhausts a Deck and needs more cards, it shuffles that seat's
Discard with the duel's seeded Raqia stream.

Ready restores the active seat's Beings. Resource refreshes Offerings to the
personal turn number, capped at eight. Play spends Offerings and one Presence,
with five Presence available per seat. End clears surviving Being damage
while Shrine damage persists. Fixture Beings and Shrines use basic stats.
Memory and Pack slots are zero. Attack and defense resolution enter through
MD-005.
