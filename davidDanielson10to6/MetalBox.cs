using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace davidDanielson10to6
{
    // The heavy box (the "metalBoxTiles" layer). Counts as two wooden boxes.
    // - Only David can push it (nothing behind or in front of it). In open water it sinks out of the level; on a platform it rests like on land.
    // - Power-shoved, it flies just two tiles (skidding over water if need be), then stops. Ending on open water sinks it.
    // - Flying into a lone wooden box: the metal box stops and the wooden box flies off supercharged (glowing red).
    // - Flying into two or more wooden boxes: same as two wooden boxes hitting them.
    // - Flying into another metal box: pushes it one tile ahead, so the flying box still covers its two tiles.
    // - Flying wooden boxes can't move it; only a supercharged (red) box can, sending it on a normal two-tile flight.
    public class MetalBox : Box
    {
        public MetalBox(Texture2D texture, Vector2 coordinates) : base(texture, coordinates) { }

        public override int Weight => 2;
        public override bool FloatsWhenSunk => false;
        public override bool SkidsOnWater => true;
        public override bool SuperchargesLoneWoodenBox => true;
        public override int? FlightRange => 2;

        // The metal sprite sits to the right of the wooden one, with a gap between them
        protected override int SpriteX => 101;
    }
}
