using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace davidDanielson10to6
{
    // The ordinary box (the "boxTiles" layer).
    // David can push two of these in a row, they float as a platform when sunk, and they skid across water when shoved.
    public class WoodenBox : Box
    {
        public WoodenBox(Texture2D texture, Vector2 coordinates) : base(texture, coordinates) { }

        public override int Weight => 1;
        public override bool FloatsWhenSunk => true;
        public override bool SkidsOnWater => true;
    }
}
