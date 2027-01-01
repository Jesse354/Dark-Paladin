# Visual review checklist (animations and models)

Required on every animation or model review, alongside the numbers checks (Clanka, Jan 1, 2027, 10:07 AM MT).
In your sign-off, name each item you looked at and which sheet, render or video you checked it on.

## Orientation
- [ ] Weapons and props face the right way (blade edge, axe bit, bow belly away from the body with the string on his side, arrow pointing downrange).
- [ ] The character faces +Z in Unity and the clip's forward matches the direction he moves.
- [ ] Left and right aren't swapped (hands, sockets, mirrored clips).

## Contact
- [ ] Hands actually close on grips and hafts, with no floating fingers.
- [ ] The draw hand meets the bowstring on every contact frame.
- [ ] Feet plant on the floor at the planted frames, with no sliding, sinking or hovering.
- [ ] Sockets line up with the prop (no offset or wrong rotation at Hand_Prop_L/R or Spine_Back_Prop).

## Clipping
- [ ] Weapons don't pass through the surcoat, cloak, tabard or helm at any frame.
- [ ] Limbs and armor don't interpenetrate (pauldrons vs. helm, gauntlet vs. visor, mail poking through cloth).
- [ ] Stowed weapons clear the cloak.

## Read
- [ ] The pose reads at gameplay camera distance, not only in close-up.
- [ ] Enemy telegraphs read clearly before they hit (windup visible from the player's camera).

## Sign-off template
Reviewer / date (MT) / asset and commit / sheets checked / orientation OK? / contact OK? / clipping OK? / notes
