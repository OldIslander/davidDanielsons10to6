using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace davidDanielson10to6
{
    // Everything boxes have in common: position, sliding one tile at a time, and drawing.
    // WoodenBox and MetalBox only answer the questions below; Level makes all the decisions using those answers.
    public abstract class Box
    {
        private Texture2D texture;
        public Vector2 positionCoordinates;
        private Vector2 offset; //For the slide animation. Pixel offset added to the drawn position: Move() sets it to one tile back, then Update() shrinks it to zero.
        private Vector2 incrementor; //movement incrementor

        const int block = 48; // Length/height of 1 tile

        private int width = 54;
        private int height = 90;

        private bool sliding = false; // True while the box is moving between two tiles (pushed or flying)
        public bool sunk = false; // A sunk box sits in a water tile and acts as a platform David can walk on
        public bool glowing = false; // Supercharged by a metal box: glows red until its flight ends

        // Pushing and power-shove weight. David can push or shove a line of boxes weighing 2 at most.
        // A metal box counts as two wooden boxes.
        public abstract int Weight { get; }

        // Pushed or stopped on open water: true = floats and becomes a platform, false = sinks out of the level
        public abstract bool FloatsWhenSunk { get; }

        // Can skid across water while flying after a power-shove
        public abstract bool SkidsOnWater { get; }

        // A flying metal box that hits a lone wooden box stops and supercharges it (see Level.UpdateFlight)
        public virtual bool SuperchargesLoneWoodenBox => false;

        // Coming to rest on a platform pushes that platform under, and this box becomes the platform instead
        public virtual bool PushesPlatformUnder => false;

        // Colour multiplied over the sprite (until each kind has its own sprite)
        protected virtual Color Tint => Color.White;

        public bool IsMoving => sliding;

        protected Box(Texture2D BoxTexture, Vector2 coordinates)
        {
            texture = BoxTexture;
            positionCoordinates = coordinates;
        }

        //Starts a push one tile in the given direction (a unit vector like (0,1)).
        //Same 2px per frame as David, so they move in step.
        public void Push(Vector2 direction)
        {
            Move(direction, 2);
        }

        //One tile of power-shove flight. Level calls this again for every tile the box flies.
        //Speed is px per frame: 4 is twice David's speed, 6 (supercharged) is three times. Both divide a 48px tile evenly.
        public void Fly(Vector2 direction, int speed)
        {
            Move(direction, speed);
        }

        //positionCoordinates moves to the new tile right away, so Level's collision checks and draw order already treat the box as there.
        //The offset starts one tile back and shrinks by 'speed' px a frame, sliding the sprite into place (Update() returns true when it arrives).
        private void Move(Vector2 direction, int speed)
        {
            positionCoordinates += direction;
            offset = -direction * block;
            incrementor = direction * speed;
            sliding = true;
        }

        //Returns true on the frame the box arrives on its tile, so Level can decide what happens next
        public bool Update()
        {
            if (!sliding)
            {
                return false;
            }

            offset += incrementor;

            if (offset == Vector2.Zero)
            {
                incrementor = Vector2.Zero;
                sliding = false;
                return true;
            }

            return false;
        }

        public void Draw(SpriteBatch _spriteBatch)
        {
            Rectangle sourceRectangle = new Rectangle(0, 0, width, height);
            Rectangle destinationRectangle = new Rectangle((int)(positionCoordinates.X * block + offset.X) - 1, (int)(positionCoordinates.Y * block + offset.Y) - 45, width, height);

            //No sinking sprite yet, so a sunk box is just drawn at half brightness
            //No glowing sprite either, so a supercharged box is tinted red
            Color tint = glowing ? Color.OrangeRed : Tint;
            if (sunk)
            {
                tint = Color.Lerp(Color.Black, tint, 0.5f);
            }

            _spriteBatch.Draw(texture, destinationRectangle, sourceRectangle, tint);
        }
    }
}
