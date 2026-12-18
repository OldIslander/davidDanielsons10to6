using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace davidDanielson10to6
{
    // The heavy box (the "metalBoxTiles" layer). Counts as two wooden boxes.
    // Only David can push it (nothing behind or in front of it), it sinks out of the level in open water,
    // it never skids, and when it flies into a lone wooden box it stops and supercharges that box.
    // A supercharged wooden box glows red, carries the momentum of two boxes, flies at 3x David's speed,
    // and only stops when it hits something (it doesn't stop on reaching land after skidding).
    // If it hits a single box, it stops and that box glows and flies on instead.
    // Landing on a floating platform pushes that platform under, and the metal box floats as the platform instead.
    public class MetalBox : Box
    {
        public MetalBox(Texture2D texture, Vector2 coordinates) : base(texture, coordinates) { }

        public override int Weight => 2;
        public override bool FloatsWhenSunk => false;
        public override bool SkidsOnWater => false;
        public override bool SuperchargesLoneWoodenBox => true;
        public override bool PushesPlatformUnder => true;

        // No metal sprite yet, so the wooden sprite is tinted
        protected override Color Tint => Color.LightSteelBlue;
    }
}
