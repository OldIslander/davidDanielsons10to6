using System;
using System.Collections.Generic;
using System.Linq;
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

        List<Flight> flights = new List<Flight>(); // Every group of boxes currently flying after a power-shove. David can keep walking and shoving meanwhile.
        Flight flight; // The flight UpdateFlights is working on right now (null otherwise)
        int currentFlight = -1; // Its index in 'flights'

        Player david;

        WaterTile water;

        private Dictionary<Vector2, int> groundLayer; //mod 10
        private Dictionary<Vector2, int> brushLayer; //mod 8 (empty if the level has no brush layer)
        public Dictionary<Vector2, int> collision;
        //public Dictionary<Vector2, int> boxLayer;

        // Size of the map in tiles, worked out from the ground layer
        private int mapWidth;
        private int mapHeight;

        // Size of the map in pixels, so the window can be made to fit it
        public int PixelWidth => mapWidth * 48;
        public int PixelHeight => mapHeight * 48;

        // Box layer values: the box tileset has the wooden box in its first column and the metal box in its third (with an empty tile between).
        // Like the ground (mod 10) and brush (mod 8) layers, the column is the value mod the number of columns in the tileset,
        // so rows added under these later (other looks for the same box) still read as the right kind.
        const int boxTilesetColumns = 5; // Must match the box tileset's column count in Tiled
        const int woodenBoxColumn = 0;
        const int metalBoxColumn = 2;



        public Level(string folder, Texture2D Ground, Texture2D Brush, Texture2D playerTexture, Texture2D waterTexture, Texture2D BT)
        {
            david = new Player(playerTexture);
            water = new WaterTile(waterTexture, 24);
            ground = Ground;
            brush = Brush;
            boxTexture = BT;

            string folderPath = "../../../Content/" + folder;

            groundLayer = LoadLayer(LayerFile(folderPath, "ground"));
            collision = LoadLayer(LayerFile(folderPath, "collision"));

            // Not every level has brush
            string brushFile = LayerFile(folderPath, "brush");
            brushLayer = brushFile != null ? LoadLayer(brushFile) : new Dictionary<Vector2, int>();

            mapWidth = (int)groundLayer.Keys.Max(k => k.X) + 1;
            mapHeight = (int)groundLayer.Keys.Max(k => k.Y) + 1;

            MakeObjects(LayerFile(folderPath, "boxes"));
        }

        // Finds a layer's CSV in the level folder. Tiled names them <map name>_<layer>.csv, e.g. testLevel2tmx_ground.csv or just _ground.csv.
        // Returns null if the level has no such layer.
        private string LayerFile(string folderPath, string layer)
        {
            return Directory.GetFiles(folderPath, "*_" + layer + ".csv").FirstOrDefault();
        }

        private Dictionary<Vector2, int> LoadLayer(string file)
        {
            Dictionary<Vector2, int> map = new();

            using StreamReader reader = new(file); //Using this to read in csv file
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

        private void MakeObjects(string file) //Adds a box to the box list for every tile in the box layer, wooden or metal by tileset column
        {

            using StreamReader reader = new(file); //Using this to read in csv file
            int y = 0;
            string line;

            while ((line = reader.ReadLine()) != null)
            {
                string[] items = line.Split(',');

                for (int x = 0; x < items.Length; x++)
                {
                    if ((int.TryParse(items[x], out int value) && value != -1))
                    {                  
                        Vector2 tile = new Vector2(x, y);

                        switch (value % boxTilesetColumns)
                        {
                            case metalBoxColumn:
                                boxes.Add(new MetalBox(boxTexture, tile));
                                break;

                            case woodenBoxColumn:
                            default: // Anything unexpected becomes a wooden box, so a box never silently goes missing
                                boxes.Add(new WoodenBox(boxTexture, tile));
                                break;
                        }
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

        private Box SunkBoxAt(Vector2 tile)
        {
            return boxes.Find(b => b.sunk && b.positionCoordinates == tile);
        }

        // Water with no platform floating in it
        private bool IsOpenWater(Vector2 tile)
        {
            return InBounds(tile) && IsWater(tile) && SunkBoxAt(tile) == null;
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
            return InBounds(tile) && (!IsWater(tile) || SunkBoxAt(tile) != null);
        }

        // The unbroken line of upright boxes starting at 'start' and going in 'direction', nearest first.
        // Brush between two boxes ends the line.
        private List<Box> LineOfBoxes(Vector2 start, Vector2 direction)
        {
            List<Box> line = new List<Box>();
            Vector2 tile = start;

            Box box;
            while ((box = UprightBoxAt(tile)) != null)
            {
                line.Add(box);

                if (WallBetween(tile, direction))
                {
                    break;
                }

                tile += direction;
            }

            return line;
        }

        // Can a box move one tile from 'from' in 'direction'?
        // Boxes don't mind water (they sink into it or skid over it), but brush, the map edge, David and upright boxes stop them.
        private bool BoxCanEnter(Vector2 from, Vector2 direction)
        {
            Vector2 target = from + direction;
            return !WallBetween(from, direction) && InBounds(target) && !david.OccupiesTile(target) && UprightBoxAt(target) == null;
        }

        // Can David step from 'from' in 'direction'? If there are boxes in the way, he has to be able to push them.
        // David pushes at most weight 2: one or two wooden boxes, or one metal box on its own.
        private bool CanMove(Vector2 from, Vector2 direction)
        {
            Vector2 target = from + direction;

            if (WallBetween(from, direction) || !CanWalkOn(target))
            {
                return false;
            }

            List<Box> line = LineOfBoxes(target, direction);

            if (line.Count == 0)
            {
                return true;
            }

            if (line.Sum(b => b.Weight) > 2)
            {
                return false;
            }

            // A box that's flying (or still sliding) can't be pushed: it blocks David like a wall
            if (line.Exists(b => b.IsMoving || InFlight(b)))
            {
                return false;
            }

            return BoxCanEnter(line[line.Count - 1].positionCoordinates, direction);
        }

        public void setPlayerCollision()
        {
            Vector2 p = david.positionCoordinates;

            david.collision.X = CanMove(p, down) ? 0 : 1;
            david.collision.Y = CanMove(p, up) ? 0 : 1;
            david.collision.Z = CanMove(p, right) ? 0 : 1;
            david.collision.W = CanMove(p, left) ? 0 : 1;
        }

        // What happens to a box that has stopped moving, depending on what it stopped on:
        // - open water: a wooden box sinks and floats as a platform, a metal box sinks out of the level
        // - a platform or land: nothing (a platform counts as land)
        private void Settle(Box box)
        {
            Vector2 tile = box.positionCoordinates;

            if (!InBounds(tile) || !IsWater(tile))
            {
                return;
            }

            if (SunkBoxAt(tile) != null)
            {
                return;
            }

            if (box.FloatsWhenSunk)
            {
                box.sunk = true;
            }
            else
            {
                boxes.Remove(box);
            }
        }

        // David released A: shove the line of boxes in front of him, if it's light enough (weight 2 at most)
        private void StartPowerShove()
        {
            Vector2 p = david.positionCoordinates;
            Vector2 direction = david.Facing;

            if (WallBetween(p, direction))
            {
                return;
            }

            List<Box> line = LineOfBoxes(p + direction, direction);

            // Nothing to shove, or too heavy even for David. (This also covers a metal box with any box right in front of it: neither moves.)
            if (line.Count == 0 || line.Sum(b => b.Weight) > 2)
            {
                return;
            }

            if (line.Exists(b => b.IsMoving || InFlight(b)))
            {
                return; // Can't shove a box that's already moving
            }

            line.Reverse(); // A flight lists its front box first
            flights.Add(new Flight(line, direction));
        }

        // Is this box part of any flight?
        private bool InFlight(Box box)
        {
            if (flight != null && flight.Boxes.Contains(box))
            {
                return true;
            }

            for (int i = 0; i < flights.Count; i++)
            {
                if (i != currentFlight && flights[i] != null && flights[i].Boxes.Contains(box))
                {
                    return true;
                }
            }

            return false;
        }

        // Is this box flying as part of a different flight from the one being worked on?
        private bool InOtherFlight(Box box)
        {
            return InFlight(box) && !(flight != null && flight.Boxes.Contains(box));
        }

        // Runs every frame: moves each flight on. A flight can end (becomes null) or be replaced by the boxes it launched.
        private void UpdateFlights()
        {
            for (currentFlight = 0; currentFlight < flights.Count; currentFlight++)
            {
                flight = flights[currentFlight];
                UpdateFlight();
                flights[currentFlight] = flight;
            }

            currentFlight = -1;
            flight = null;
            flights.RemoveAll(f => f == null);
        }

        // Stops every flying box where it is
        private void EndFlight()
        {
            foreach (Box box in flight.Boxes)
            {
                box.glowing = false;
                Settle(box);
            }

            flight = null;
        }

        // Called once the flying boxes have finished a tile. Returns true if that ended the flight.
        private bool LandFlight()
        {
            // A box that can't skid stops (and sinks) the moment it reaches open water
            if (flight.Boxes.Exists(b => !b.SkidsOnWater && IsOpenWater(b.positionCoordinates)))
            {
                EndFlight();
                return true;
            }

            // A metal box only flies two tiles. If they end over open water, it sinks right there.
            if (flight.TilesLeft != null)
            {
                flight.TilesLeft--;
                if (flight.TilesLeft <= 0)
                {
                    EndFlight();
                    return true;
                }
            }

            // Wooden boxes skid over water, and stop as soon as the front one reaches land (a platform counts as land).
            // Any box still over water then sinks. A supercharged box doesn't stop on land; only a collision stops it.
            if (IsOpenWater(flight.Front.positionCoordinates))
            {
                flight.Skidding = true;
            }
            else if (flight.Skidding && !flight.Supercharged)
            {
                EndFlight();
                return true;
            }

            return false;
        }

        // Newton's cradle: the flight hits a line of resting wooden boxes.
        // Picture the moving boxes and the line they hit as one row. The momentum (the flight's weight; 2 for metal or supercharged) passes to the far end:
        // the boxes at the far end whose weights fit within it start flying, and everything behind them stops.
        //   1 wood hits 1 wood: the hit box flies.     2 wood hit 1 wood: the front shooter and the hit box fly.
        //   2 wood hit 2+ wood: the furthest two fly.   Metal or red hits 2+ wood: the furthest two fly.
        private void PassMomentum(List<Box> line)
        {
            Vector2 direction = flight.Direction;
            int momentum = flight.Momentum;

            List<Box> row = new List<Box>(flight.Boxes);
            row.Reverse(); // back to front
            row.AddRange(line); // then the hit boxes, nearest first

            List<Box> launched = new List<Box>(); // front first
            int weight = 0;

            for (int i = row.Count - 1; i >= 0; i--)
            {
                if (weight + row[i].Weight > momentum)
                {
                    break;
                }

                weight += row[i].Weight;
                launched.Add(row[i]);
            }

            // Nothing light enough to move, or the far box is up against brush: the hit just stops the flight
            if (launched.Count == 0 || !BoxCanEnter(row[row.Count - 1].positionCoordinates, direction))
            {
                EndFlight();
                return;
            }

            // Hitting more than one box ends any red glow; whatever flies on is a normal flight
            foreach (Box box in flight.Boxes)
            {
                box.glowing = false;
                if (!launched.Contains(box))
                {
                    Settle(box);
                }
            }

            flight = new Flight(launched, direction);
        }

        // Works on 'flight'. Each time its boxes are sitting on whole tiles, decide what happens next and start the next tile.
        private void UpdateFlight()
        {
            if (flight == null || flight.Boxes.Exists(b => b.IsMoving))
            {
                return;
            }

            if (flight.Arrived)
            {
                flight.Arrived = false;
                if (LandFlight())
                {
                    return;
                }
            }

            // Loops only when a hit changes who's flying, so the new front box can carry on in the same frame
            while (flight != null)
            {
                Box front = flight.Front;
                Vector2 direction = flight.Direction;
                Vector2 ahead = front.positionCoordinates + direction;

                // Brush, the map edge or David: stop
                if (WallBetween(front.positionCoordinates, direction) || !InBounds(ahead) || david.OccupiesTile(ahead))
                {
                    EndFlight();
                    return;
                }

                List<Box> line = LineOfBoxes(ahead, direction);

                // A box David is in the middle of pushing, or a box in another flight, counts as a wall
                if (line.Exists(b => b.IsMoving || InOtherFlight(b)))
                {
                    EndFlight();
                    return;
                }

                // Nothing in the way: fly one more tile
                if (line.Count == 0)
                {
                    foreach (Box box in flight.Boxes)
                    {
                        box.Fly(direction, flight.Speed);
                    }
                    flight.Arrived = true;
                    return;
                }

                Box hit = line[0];

                if (hit is MetalBox)
                {
                    // Metal flying into metal: push it one tile ahead and keep flying, so the flyer still covers its two tiles
                    if (front is MetalBox)
                    {
                        if (line.Count == 1 && BoxCanEnter(hit.positionCoordinates, direction))
                        {
                            hit.Fly(direction, flight.Speed); // A plain slide, not a flight: it settles (or sinks) on its own when it arrives
                            front.Fly(direction, flight.Speed);
                            flight.Arrived = true;
                            return;
                        }

                        EndFlight();
                        return;
                    }

                    // A red box passes its flight to a metal box, which then flies its normal two tiles.
                    // (A metal box with something right in front of it can't move, same as when David shoves it.)
                    if (flight.Supercharged && line.Count == 1 && BoxCanEnter(hit.positionCoordinates, direction))
                    {
                        front.glowing = false;
                        Settle(front);
                        flight = new Flight(new List<Box> { hit }, direction);
                        continue;
                    }

                    // Ordinary flying wooden boxes, even two, can't move a metal box
                    EndFlight();
                    return;
                }

                // Momentum can't pass through a metal box further along the line either
                if (line.Exists(b => b is MetalBox))
                {
                    EndFlight();
                    return;
                }

                // Supercharging (glowing red: momentum 2, 4x David's speed, doesn't stop on land, only when it hits something):
                // - a flying metal box that hits a lone wooden box stops, and the wooden box flies off supercharged
                // - a red box that hits a single wooden box stops, and passes the glow on to that box
                bool passGlow = flight.Supercharged && line.Count == 1;
                bool metalHitsLoneWood = front.SuperchargesLoneWoodenBox && line.Count == 1;

                if (passGlow || metalHitsLoneWood)
                {
                    if (!BoxCanEnter(hit.positionCoordinates, direction))
                    {
                        EndFlight(); // No room for it to fly: the hitter just stops
                        return;
                    }

                    front.glowing = false;
                    Settle(front);
                    hit.glowing = true;
                    flight = new Flight(new List<Box> { hit }, direction) { Supercharged = true };
                    continue;
                }

                PassMomentum(line);
            }
        }

        public void Update()
        {

            water.Update();

            //Collision checking for our main man David Danielson
            setPlayerCollision();

            Vector2 before = david.positionCoordinates;
            david.Update();

            // If David just started a step onto a box, push the box (and the one behind it, if any) the same way
            Vector2 step = david.positionCoordinates - before;
            if (step != Vector2.Zero)
            {
                List<Box> pushed = LineOfBoxes(david.positionCoordinates, step);
                if (pushed.Count > 0)
                {
                    foreach (Box box in pushed)
                    {
                        box.Push(step);
                    }
                    david.StartPush();
                }
            }

            if (david.ShoveRequested)
            {
                david.ShoveRequested = false;

                StartPowerShove();
            }

            // ToList() because settling can remove a box (a metal box sinking) while we loop
            foreach (Box box in boxes.ToList())
            {
                bool arrived = box.Update();

                // Flying boxes are handled by UpdateFlights; a pushed box settles when its push ends
                if (arrived && !InFlight(box))
                {
                    Settle(box);
                }
            }

            UpdateFlights();
        }

        public void Draw(SpriteBatch _spriteBatch)
        {
            water.Draw(_spriteBatch);

            _spriteBatch.Begin();

            // Ground first, then sunk boxes on top of the water, so everything else draws over them
            for (int y = 0; y < mapHeight; y++)
            {
                for (int x = 0; x < mapWidth; x++)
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
            for (int y = 0; y < mapHeight; y++)
            {
                for (int x = 0; x < mapWidth; x++)
                {
                    Vector2 position = new Vector2(x, y);
                    if (brushLayer.TryGetValue(position, out int brushTile) && brushTile != -1)
                    {
                        Rectangle sourceRectangle = new Rectangle(54 * (brushTile % 8), 54 * (brushTile / 8), 54, 54);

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
