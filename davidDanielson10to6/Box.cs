using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using SharpDX.Direct3D9;

namespace davidDanielson10to6
{
    public class Box
    {
        private Texture2D texture;
        public Vector2 positionCoordinates;
        private Vector2 offset; //For the pushing animation. When a box is being pushed, this offset will be added to the final resulting position until its position variable is updated.
        private Vector2 incrementor; //movement incrementor

        const int block = 48; // Length/height of 1 tile

        private int width = 54;
        private int height = 90;

        public bool beingPushed = false;
        public bool sunk = false; // A sunk box sits in a water tile and acts as a platform David can walk on

        public Box(Texture2D BoxTexture, Vector2 coordinates)
        {
            texture = BoxTexture;
            positionCoordinates = coordinates;
        }

        //Starts a push one tile in the given direction (a unit vector like (0,1)).
        //Like David, the box's coordinates jump to the new tile right away; the offset then slides the sprite there over the next 24 frames.
        public void Push(Vector2 direction)
        {
            positionCoordinates += direction;
            offset = -direction * block;
            incrementor = direction * 2; // same 2px per frame as David, so they move in step
            beingPushed = true;
        }

        //Returns true on the frame a push finishes, so Level can check whether the box landed in water
        public bool Update()
        {
            if (!beingPushed)
            {
                return false;
            }

            offset += incrementor;

            if (offset == Vector2.Zero)
            {
                incrementor = Vector2.Zero;
                beingPushed = false;
                return true;
            }

            return false;
        }

        public void Draw(SpriteBatch _spriteBatch)
        {
            Rectangle sourceRectangle = new Rectangle(0, 0, width, height);
            Rectangle destinationRectangle = new Rectangle((int)(positionCoordinates.X * block + offset.X) - 1, (int)(positionCoordinates.Y * block + offset.Y) - 45, width, height);

            //No sinking sprite yet, so a sunk box is just drawn darker
            Color tint = sunk ? Color.Gray : Color.White;

            _spriteBatch.Draw(texture, destinationRectangle, sourceRectangle, tint);
        }
    }
}
