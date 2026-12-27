using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Collections.Generic;
using System.IO;

namespace davidDanielson10to6
{
    public class DDMain : Game
    {
        private GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch;

        private Level level;

        private WaterTile water;

        private Player david;

        private bool resetKeyWasDown = false; // Whether R was down last frame, so holding it only resets once

        public DDMain()
        {
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;
        }


        protected override void Initialize()
        {
            _graphics.PreferredBackBufferWidth = 1297;
            _graphics.PreferredBackBufferHeight = 864;
            _graphics.ApplyChanges();

            base.Initialize();
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);

            StartLevel();

            // Size the window to fit the level
            _graphics.PreferredBackBufferWidth = level.PixelWidth;
            _graphics.PreferredBackBufferHeight = level.PixelHeight;
            _graphics.ApplyChanges();
        }

        // Builds the level from its CSV files. Also used to reset: a brand new Level puts David, every box and any flights back to the start.
        private void StartLevel()
        {
            // Content.Load remembers what it has already loaded, so resetting doesn't load the textures again
            Texture2D groundTexture = Content.Load<Texture2D>("groundSprites");
            Texture2D brushTexture = Content.Load<Texture2D>("brushSprites");
            Texture2D playerTexture = Content.Load<Texture2D>("worker_sprites");
            Texture2D waterTexture = Content.Load<Texture2D>("water_sprites");
            Texture2D boxTexture = Content.Load<Texture2D>("box_sprites");
            
            level = new Level("testLevel2", groundTexture, brushTexture, playerTexture, waterTexture, boxTexture);
        }

        protected override void Update(GameTime gameTime)
        {
            if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
                Exit();

            // R resets the level
            bool resetKeyDown = Keyboard.GetState().IsKeyDown(Keys.R);
            if (resetKeyDown && !resetKeyWasDown)
            {
                StartLevel();
            }
            resetKeyWasDown = resetKeyDown;

            level.Update();

            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Color.CornflowerBlue); 

            level.Draw(_spriteBatch);

            base.Draw(gameTime);
        }
    }
}
