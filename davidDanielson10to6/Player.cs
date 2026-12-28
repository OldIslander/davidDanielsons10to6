using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System.Net;


namespace davidDanielson10to6
{
    internal class Player
    {
        private Texture2D Texture { get; set; }
        private int height = 66;// David is big; he stands taller than a tile
        private int width = 54;
        
        private int totalFrames = 4; // David's walk and push cycles are 4 frames in any direction
        private int currentFrame = 0;
        private int direction = 0; // Stores the last direction walked in. Used for animation
        private int currentDelay = 0; //Animation Delay
        private int delay = 6;
        
        const int block = 48; // Length/height of 1 tile
        int cur = 0; //Keeps track of how many pixels have been traversed in a move
        private bool moving;
        private bool pushing; // True while David is pushing a box. Set by Level; stays on between back-to-back pushes
        private bool charging; // True while A is held: the power-shove is ready (David glows red but can still walk)
        private bool shoveQueued; // A was released mid-step: shove as soon as the step ends

        // After a shove David holds the push pose for this many updates (60 a second), and can't move or turn meanwhile
        const int shovePoseFrames = 4;
        private int shovePoseTimer = 0;

        private Color chargeTint = new Color(255, 110, 110); // Red tint while a power-shove is ready

        public Vector2 previousCoordinates; // The tile David is stepping away from (only matters while he's moving)
        public bool ShoveRequested; // Set when A is released. Level performs the shove and clears this.

        // Pushing rows on the sprite sheet sit under the 4 walking rows: down, up, left, right
        const int pushDownRow = 4;
        const int pushUpRow = 5;
        const int pushLeftRow = 6;
        const int pushRightRow = 7;

        private Vector2 position = new Vector2(240, 115); // David Starts here
        public Vector2 positionCoordinates = new Vector2(5, 3);

        public Vector4 collision = new Vector4(0,0,0,0);

        private Vector2 incrementor; //movement incrementor
        private Vector2 up = new Vector2(0, -2);
        private Vector2 down = new Vector2(0, 2);
        private Vector2 left = new Vector2(-2, 0);
        private Vector2 right = new Vector2(2, 0);

        public Player(Texture2D texture)
        {
            Texture = texture;
        }

        // Called by Level on the step where David starts pushing a box. Lasts until that step ends.
        public void StartPush()
        {
            pushing = true;
        }

        // Is David on this tile, or still partly on it while stepping off it? Flying boxes treat both as David.
        public bool OccupiesTile(Vector2 tile)
        {
            return tile == positionCoordinates || (moving && tile == previousCoordinates);
        }

        // The direction David faces, as a one-tile step: (0,1) is down
        public Vector2 Facing
        {
            get
            {
                switch (direction)
                {
                    case 0: return new Vector2(0, 1);
                    case 1: return new Vector2(0, -1);
                    case 2: return new Vector2(1, 0);
                    default: return new Vector2(-1, 0);
                }
            }
        }

        // Sprite sheet row for the current animation
        private int AnimationRow()
        {
            if (!pushing && shovePoseTimer == 0)
            {
                return direction;
            }

            switch (direction)
            {
                case 0: return pushDownRow;
                case 1: return pushUpRow;
                case 2: return pushRightRow;
                default: return pushLeftRow;
            }
        }

        private bool ArrowKeyDown() //This function checks if any of the arrow keys are being pressed. Cleans up other functions which use this logic =)
        {
            if(Keyboard.GetState().IsKeyDown(Keys.Down) || 
                Keyboard.GetState().IsKeyDown(Keys.Up) ||
                Keyboard.GetState().IsKeyDown(Keys.Left) || 
                Keyboard.GetState().IsKeyDown(Keys.Right))
            {
                return true;
            }

            return false;
        }

        public void Update()
        {
            //Power-shove: holding A readies it (David glows red and keeps walking as normal); releasing A shoves.
            //A shove only happens between steps, so David is always standing on a whole tile when he shoves:
            //if A is released mid-step, the shove waits until that step ends.
            if (Keyboard.GetState().IsKeyDown(Keys.A))
            {
                charging = true;
            }
            else if (charging)
            {
                charging = false;
                shoveQueued = true;
            }

            //Holding the push pose after a shove: no moving or turning until it's over
            if (shovePoseTimer > 0)
            {
                shovePoseTimer--;
                return;
            }

            if (shoveQueued && !moving)
            {
                shoveQueued = false;
                ShoveRequested = true; // Level shoves in the direction David faces
                shovePoseTimer = shovePoseFrames;
                currentFrame = 0;
                return;
            }

            //if not moving and movement keys are pressed, start moving in the given direction.
            //Collision flags (set by Level.setPlayerCollision for the current tile) are checked first,
            //so a blocked move never changes David's coordinates; he just turns to face that way.
            if (!moving && ArrowKeyDown())
            {
                previousCoordinates = positionCoordinates;

                // Each new step starts as a walk. If it's another push, Level calls StartPush() before the next Draw,
                // so a continuous push never shows a walking frame in between.
                pushing = false;

                if (Keyboard.GetState().IsKeyDown(Keys.Down))
                {
                    direction = 0;
                    if (collision.X != 1)
                    {
                        positionCoordinates.Y++;
                        incrementor = down;
                        moving = true;
                    }
                }

                else if (Keyboard.GetState().IsKeyDown(Keys.Up))
                {
                    direction = 1;
                    if (collision.Y != 1)
                    {
                        positionCoordinates.Y--;
                        incrementor = up;
                        moving = true;
                    }
                }

                else if (Keyboard.GetState().IsKeyDown(Keys.Right))
                {
                    direction = 2;
                    if (collision.Z != 1)
                    {
                        positionCoordinates.X++;
                        incrementor = right;
                        moving = true;
                    }
                }

                else if (Keyboard.GetState().IsKeyDown(Keys.Left))
                {
                    direction = 3;
                    if (collision.W != 1)
                    {
                        positionCoordinates.X--;
                        incrementor = left;
                        moving = true;
                    }
                }
            }

            if (moving)
            {
                currentDelay++;
                if (currentDelay > delay)
                {
                    currentDelay = 0;
                    currentFrame++;
                }

                if (currentFrame >= totalFrames)
                {
                    currentFrame = 0;
                }

               
                position += incrementor;
                cur += 2;

                if (cur == block)
                {
                    incrementor = new Vector2(0, 0);
                    cur = 0;
                    moving = false;

                    // Keep the push pose if the key is still held, since the next step may be another push.
                    // (Clearing it here caused a one-frame flash of the walk sprite between pushes.)
                    if (!ArrowKeyDown())
                    {
                        pushing = false;
                    }

                }
                
            }

            else
            {
                currentFrame = 0;
                pushing = false;
            }

        }

        public void Draw(SpriteBatch _spriteBatch)
        {
            Rectangle sourceRectangle = new Rectangle(width * currentFrame, height * AnimationRow(), width, height);
            Rectangle destinationRectangle = new Rectangle((int)position.X, (int)position.Y, 54, 66);


            _spriteBatch.Draw(Texture, destinationRectangle, sourceRectangle, charging ? chargeTint : Color.White);

        }


    }
}
