using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace davidDanielson10to6
{
    // The boxes currently flying after a power-shove (one metal box, or one or two wooden boxes).
    // Level moves them one tile at a time and decides at each tile what happens next.
    public class Flight
    {
        public List<Box> Boxes; // Front (furthest along) first
        public Vector2 Direction;
        public bool Skidding = false; // Set once the front box is over water; the flight stops on the next land tile
        public bool Arrived = false;  // True once the boxes have finished a tile and Level hasn't checked where they landed yet
        public bool Supercharged = false; // A wooden box launched by a metal box: momentum 2, 3x David's speed, doesn't stop on land

        public Flight(List<Box> boxes, Vector2 direction)
        {
            Boxes = boxes;
            Direction = direction;
        }

        public Box Front => Boxes[0];

        // How much "momentum" this flight carries: passed on to boxes it hits, Newton's cradle style
        public int Momentum => Supercharged ? 2 : Boxes.Sum(b => b.Weight);

        // px per frame: 4 = twice David's walking speed, 6 = three times
        public int Speed => Supercharged ? 6 : 4;
    }
}
