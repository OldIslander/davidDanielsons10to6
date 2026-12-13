using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using SharpDX.Direct3D9;

namespace davidDanielson10to6
{
    public class Level
    {
        Texture2D ground;
        Texture2D brush;

        Texture2D boxTexture;
        List<Box> boxes = new List<Box>();

        Player david;

        WaterTile water;

        private Dictionary<Vector2, int> groundLayer; //mod 10
        private Dictionary<Vector2, int> brushLayer; //mod 8
        public Dictionary<Vector2, int> collision;
        //public Dictionary<Vector2, int> boxLayer;



        public Level(string folder, Texture2D Ground, Texture2D Brush, Texture2D playerTexture, Texture2D waterTexture, Texture2D BT)
        {
            david = new Player(playerTexture);
            water = new WaterTile(waterTexture, 24);
            ground = Ground;
            brush = Brush;
            boxTexture = BT;

            groundLayer = LoadLayer("../../../Content/" + folder + "/_ground.csv");
            brushLayer = LoadLayer("../../../Content/" + folder + "/_brush.csv");
            collision = LoadLayer("../../../Content/" + folder + "/_collision.csv");

            MakeObjects("../../../Content/" + folder + "/_boxes.csv");
        }

        private Dictionary<Vector2, int> LoadLayer(string file)
        {
            Dictionary<Vector2, int> map = new();

            StreamReader reader = new(file); //Using this to read in csv file
            int y = 0;
            string line;

            while ((line = reader.ReadLine()) != null)
            {
                string[] items = line.Split(',');

                for (int x = 0; x < items.Length; x++)
                {
                    if (int.TryParse(items[x], out int value))
                    {
                        map[new Vector2(x, y)] = value;
                    }
                }

                y++;
            }

            return map;


        }

        private void MakeObjects(string file) //Adds objects to the object list
        {

            StreamReader reader = new(file); //Using this to read in csv file
            int y = 0;
            string line;

            while ((line = reader.ReadLine()) != null)
            {
                string[] items = line.Split(',');

                for (int x = 0; x < items.Length; x++)
                {
                    if ((int.TryParse(items[x], out int value) && value != -1))
                    {                  
                        boxes.Add(new Box(boxTexture, new Vector2(x, y)));
                    }
                }

                y++;
            }

        }

        // Collision arrows (from the Tiled arrow tileset) mark brush walls only. Each tile's value is a sum of these bits.
        const int wallUp = 1;
        const int wallRight = 2;
        const int wallDown = 4;
        const int wallLeft = 8;

        private Vector2 up = new Vector2(0, -1);
        private Vector2 down = new Vector2(0, 1);
        private Vector2 left = new Vector2(-1, 0);
        private Vector2 right = new Vector2(1, 0);

        private static int WallBit(Vector2 direction)
        {
            if (direction.Y < 0) return wallUp;
            if (direction.X > 0) return wallRight;
            if (direction.Y > 0) return wallDown;
            return wallLeft;
        }

        private bool InBounds(Vector2 tile)
        {
            return groundLayer.ContainsKey(tile);
        }

        // Any tile with no ground is water
        private bool IsWater(Vector2 tile)
        {
            return groundLayer[tile] == -1;
        }

        private Box UprightBoxAt(Vector2 tile)
        {
            return boxes.Find(b => !b.sunk && b.positionCoordinates == tile);
        }

        private bool SunkBoxAt(Vector2 tile)
        {
            return boxes.Exists(b => b.sunk && b.positionCoordinates == tile);
        }

        private bool HasArrow(Vector2 tile, Vector2 direction)
        {
            return collision.TryGetValue(tile, out int value) && value != -1 && (value & WallBit(direction)) != 0;
        }

        // Brush between two tiles counts whichever side the arrow was painted on
        private bool WallBetween(Vector2 from, Vector2 direction)
        {
            return HasArrow(from, direction) || HasArrow(from + direction, -direction);
        }

        // David can stand on ground, or on water that has a sunk box in it
        private bool CanWalkOn(Vector2 tile)
        {
            return InBounds(tile) && (!IsWater(tile) || SunkBoxAt(tile));
        }

        // Can David step from 'from' in 'direction'? If there's a box in the way, it has to be pushable.
        private bool CanMove(Vector2 from, Vector2 direction)
        {
            Vector2 target = from + direction;

            if (WallBetween(from, direction) || !CanWalkOn(target))
            {
                return false;
            }

            if (UprightBoxAt(target) != null)
            {
                // Boxes don't mind water (they sink into it), but brush, the map edge and other boxes stop them
                Vector2 beyond = target + direction;
                return !WallBetween(target, direction) && InBounds(beyond) && UprightBoxAt(beyond) == null;
            }

            return true;
        }

        public void setPlayerCollision()
        {
            Vector2 p = david.positionCoordinates;

            david.collision.X = CanMove(p, down) ? 0 : 1;
            david.collision.Y = CanMove(p, up) ? 0 : 1;
            david.collision.Z = CanMove(p, right) ? 0 : 1;
            david.collision.W = CanMove(p, left) ? 0 : 1;
        }

        public void Update()
        {

            water.Update();

            //Collision checking for our main man David Danielson
            setPlayerCollision();

            Vector2 before = david.positionCoordinates;
            david.Update();

            // If David just started a step onto a box, push it the same way
            Vector2 step = david.positionCoordinates - before;
            if (step != Vector2.Zero)
            {
                Box pushed = UprightBoxAt(david.positionCoordinates);
                if (pushed != null)
                {
                    pushed.Push(step);
                    david.StartPush();
                }
            }

            foreach (Box box in boxes)
            {
                // When a push ends in water with no platform yet, the box sinks and becomes one
                if (box.Update() && IsWater(box.positionCoordinates) && !SunkBoxAt(box.positionCoordinates))
                {
                    box.sunk = true;
                }
            }
        }

        public void Draw(SpriteBatch _spriteBatch)
        {
            water.Draw(_spriteBatch);

            _spriteBatch.Begin();

            // Ground first, then sunk boxes on top of the water, so everything else draws over them
            for (int y = 0; y < 18; y++)
            {
                for (int x = 0; x < 27; x++)
                {
                    Vector2 position = new Vector2(x, y);
                    if (groundLayer[position] != -1)
                    {
                        Rectangle sourceRectangle = new Rectangle(48 * (groundLayer[position] % 10), 48 * (groundLayer[position] / 10), 48, 48);

                        _spriteBatch.Draw(ground, new Rectangle(48 * x, 48 * y, 48, 48), sourceRectangle, Color.White);
                    }
                }
            }

            foreach (Box box in boxes)
            {
                if (box.sunk)
                {
                    box.Draw(_spriteBatch);
                }
            }

            // Then row by row, top to bottom, so things lower on screen overlap things above them
            for (int y = 0; y < 18; y++)
            {
                for (int x = 0; x < 27; x++)
                {
                    Vector2 position = new Vector2(x, y);
                    if (brushLayer[position] != -1)
                    {
                        Rectangle sourceRectangle = new Rectangle(54 * (brushLayer[position] % 8), 54 * (brushLayer[position] / 8), 54, 54);

                        _spriteBatch.Draw(brush, new Rectangle(48 * x - 3, 48 * y - 3, 54, 54), sourceRectangle, Color.White);
                    }
                }

                foreach (Box box in boxes)
                {
                    if (!box.sunk && box.positionCoordinates.Y == y)
                    {
                        box.Draw(_spriteBatch);
                    }
                }

                if (david.positionCoordinates.Y == y)
                {
                    david.Draw(_spriteBatch);
                }
            }

            _spriteBatch.End();

        }
    }
}
