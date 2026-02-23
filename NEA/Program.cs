using SDL2;
using System.Text.RegularExpressions;
using static SDL2.SDL;
using System.Diagnostics;

class Program
{
    public static bool running = true;
    public static int screenWidth = 1000;
    public static int screenHeight = 840;
    public static int cellSize = 40;

    public static TimeSpan bestTime = DateTime.Now.TimeOfDay;
    public static TimeSpan thisTime;
    public static DateTime startTime;

    public static string thisName;
    public static int thisPosition;

    public static Stopwatch timer = new Stopwatch();

    public enum gamemode { menu, game, gameover, leaderboard, nameInput, timeTrial }

    public static gamemode mode = gamemode.menu;

    public static bool timeTrial = false;

    public struct Score
    {
        public string name;
        public TimeSpan time;
    }

    public static Score[] scores = new Score[5];


    static void Main()
    {
        ReadLeaderboard();
        Display.Initialize(screenWidth, screenHeight);
        Display.SetUpScreen();
        Display.DisplayMenu();

        Cell.GenerateGrid(1000, 800, cellSize);

        while (running)
        {
            PollEvents();

            if (mode == gamemode.game && timeTrial == true)
            {
                Display.DisplayTimer();
                Cell.CheckTimeTrialEnd();
            }
        }

        Display.CleanUp();
    }

    // Populate leaderboard scores array with data read from a file 
    static void ReadLeaderboard()
    {
        using (StreamReader sr = new StreamReader("Leaderboard.txt"))
        {
            for (int i = 0; i < 5; i++)
            {
                scores[i].name = sr.ReadLine();
                scores[i].time = TimeSpan.Parse(sr.ReadLine());
            }
        }
    }

    // Check whether the latest time has made the leaderboard and update it if it has
    public static void UpdateLeaderboard()
    {
        bool MadeTheLeaderboard = false;

        Display.DisplayTimeTrialMazeTransition();

        if (timeTrial == false)
        {
            // Check whether this time is lower than any of the current leaderboard entries, starting at the fastest
            for (int i = 0; i < 5; i++)
            {
                if (thisTime < scores[i].time)
                {
                    MadeTheLeaderboard = true;

                    // Starting from the slowest entry on the leaderboard shuffle the entries down a position until it reaches the position for this time
                    for (int j = 3; j >= i; j--)
                    {
                        scores[j + 1].name = scores[j].name;
                        scores[j + 1].time = scores[j].time;
                    }

                    // Display new high score screen
                    Display.DisplayNameInput();

                    // Change mode for entering leaderboard name, the new leaderboard entry is written as part of DetectNameInputKeys()
                    thisName = "";
                    thisPosition = i;
                    mode = gamemode.nameInput;

                    break;
                }
            }
        }

        if (!MadeTheLeaderboard)
        {
            if (timeTrial == false)
            {
                Display.DisplayLevelEnd();
                Program.mode = Program.gamemode.gameover;
            }
        }
    }
    
    // Initialize various maze elements
    public static void PrepareMaze()
    {
        Display.SetUpScreen();
        Cell.ResetMaze();
        Cell.GenerateMaze(0);

        for (int i = 0; i < Cell.cells.Count; i++)
        {
            Cell.cells[i].Draw();
        }
        SDL_RenderPresent(Display.renderer);

        mode = gamemode.game;

        Program.startTime = DateTime.Now;
    }

    // Deal with keyboard events by passing them to game mode specific functions
    static void PollEvents()
    {
        while (SDL_PollEvent(out SDL_Event e) == 1)
        {
            if (mode == gamemode.menu)
            {
                DetectMenuKeys(e);
            }
            else if (mode == gamemode.gameover)
            {
                DetectGameOverKeys(e);
            }
            else if (mode == gamemode.leaderboard)
            {
                DetectLeaderboardKeys(e);
            }
            else if (mode == gamemode.nameInput)
            {
                DetectNameInputKeys(e);
            }
            
            else if (mode == gamemode.timeTrial)
            {
                DetectTimeTrialMenuKeys(e);
            }
            else
            {
                DetectGameplayKeys(e);
            }
        }
    }

    // Main menu keyboard inputs
    public static void DetectMenuKeys(SDL_Event e)
    {
        switch (e.type)
        {
            case SDL_EventType.SDL_KEYDOWN:

                if (e.key.keysym.sym == SDL_Keycode.SDLK_q)
                {
                    System.Environment.Exit(1);
                }

                else if (e.key.keysym.sym == SDL_Keycode.SDLK_s)
                {
                    PrepareMaze();
                }

                else if (e.key.keysym.sym == SDL_Keycode.SDLK_l)
                {
                    mode = gamemode.leaderboard;
                    Display.DisplayLeaderboard();
                }

                else if (e.key.keysym.sym == SDL_Keycode.SDLK_t)
                {
                    mode = gamemode.timeTrial;
                    Display.DisplayTimeTrialMenu();
                }
                break;
        }
    }

    // Game over screen keyboard inputs
    public static void DetectGameOverKeys(SDL_Event e)
    {
        switch (e.type)
        {
            case SDL_EventType.SDL_KEYDOWN:
                if (e.key.keysym.sym == SDL_Keycode.SDLK_y)
                {
                    PrepareMaze();
                }
                else if (e.key.keysym.sym == SDL_Keycode.SDLK_n)
                {
                    mode = gamemode.menu;
                    Display.DisplayMenu();
                }

                break;
        }
    }

    // Leaderboard screen keyboard inputs
    public static void DetectLeaderboardKeys(SDL_Event e)
    {
        switch (e.type)
        {
            case SDL_EventType.SDL_KEYDOWN:
                if (e.key.keysym.sym == SDL_Keycode.SDLK_q)
                {
                    mode = gamemode.menu;
                    Display.DisplayMenu();
                }
                break;
        }
    }

    // New leaderboard entry keyboard inputs
    public static void DetectNameInputKeys(SDL_Event e)
    {
        switch (e.type)
        {
            case SDL_EventType.SDL_KEYDOWN:
                // Enter key means the player has finished entering their name - write the leaderboard to file
                if (e.key.keysym.sym == SDL_Keycode.SDLK_RETURN)
                {
                    scores[thisPosition].name = thisName;
                    scores[thisPosition].time = thisTime;

                    // Write leaderboard to file
                    using (StreamWriter sw = new StreamWriter("Leaderboard.txt", false))
                    {
                        for (int k = 0; k < 5; k++)
                        {
                            sw.WriteLine(scores[k].name);
                            sw.WriteLine(scores[k].time.ToString());
                        }
                    }
                    mode = gamemode.leaderboard;
                    Display.DisplayLeaderboard();
                }

                // Use regex to limit name input to alphanumeric
                else if (Regex.IsMatch(((char)e.key.keysym.sym).ToString(), "[A-Za-z0-9]"))
                {
                    thisName += (char)e.key.keysym.sym;
                    Display.DisplayNameInput();
                }

                // Delete key - remove the last character
                else if (e.key.keysym.sym == SDL_Keycode.SDLK_BACKSPACE)
                {
                    if (thisName.Length > 0)
                    {
                        thisName = thisName.Remove(thisName.Length - 1);
                        Display.DisplayNameInput();
                    }

                }
                break;
        }
    }

    // Game in progress keyboard inputs
    public static void DetectGameplayKeys(SDL_Event e)
    {
        Display.DisplayText("Exit (Q)", 5, 800);
        switch (e.type)
        {
            case SDL_EventType.SDL_QUIT:
                running = false;
                break;

            case SDL_EventType.SDL_KEYDOWN:
                if (e.key.keysym.sym == SDL_Keycode.SDLK_w)
                {
                    // move up
                    Cell.cells[Cell.playerLocation].Move(Cell.myDirection.Up);
                }

                else if (e.key.keysym.sym == SDL_Keycode.SDLK_s)
                {
                    // move down
                    Cell.cells[Cell.playerLocation].Move(Cell.myDirection.Down);
                }

                else if (e.key.keysym.sym == SDL_Keycode.SDLK_a)
                {
                    //move left
                    Cell.cells[Cell.playerLocation].Move(Cell.myDirection.Left);
                }
                else if (e.key.keysym.sym == SDL_Keycode.SDLK_d)
                {
                    //move right
                    Cell.cells[Cell.playerLocation].Move(Cell.myDirection.Right);
                }
                else if (e.key.keysym.sym == SDL_Keycode.SDLK_q)
                {
                    mode = gamemode.menu;
                    Display.DisplayMenu();
                }

                break;
        }
    }

    // Time trial menu keyboard inputs
    public static void DetectTimeTrialMenuKeys(SDL_Event e)
    {
        switch (e.type)
        {
            case SDL_EventType.SDL_KEYDOWN:
                if (e.key.keysym.sym == SDL_Keycode.SDLK_y)
                {
                    timeTrial = true;
                    Display.timeLimitMilliseconds = 180000;
                    PrepareMaze();
                    Program.timer.Restart();
                }

                else if (e.key.keysym.sym == SDL_Keycode.SDLK_n)
                {
                    mode = gamemode.menu;
                    Display.DisplayMenu();
                }

                break;
        }
    }
}

public class Display
{
    // Class variables
    static public IntPtr window, renderer, font, surface, message;
    static public SDL_Color fontcolor;

    static public int timeLimitMilliseconds;

    static public long millisecondsLeft;

    public static void SetUpScreen()
    {
        // Sets the color that the screen will be cleared with
        SDL_SetRenderDrawColor(renderer, 0, 0, 0, 0);

        // Clears the current render surface
        SDL_RenderClear(renderer);

        // Switches out the currently presented render surface with the one we just did work on
        SDL_RenderPresent(renderer);
    }

    public static void Initialize(int width, int height)
    {
        // Initializes SDL
        if (SDL_Init(SDL_INIT_VIDEO) < 0)
        {
            Console.WriteLine($"There was an issue initializing SDL. {SDL_GetError()}");
        }

        // Create a new window with a title and size
        window = SDL_CreateWindow(
            "Dungeon Crawler",
            SDL_WINDOWPOS_UNDEFINED,
            SDL_WINDOWPOS_UNDEFINED,
            width,
            height,
            SDL_WindowFlags.SDL_WINDOW_SHOWN);

        if (window == IntPtr.Zero)
        {
            Console.WriteLine($"There was an issue creating the window. {SDL_GetError()}");
        }

        // Creates a new SDL hardware renderer
        renderer = SDL_CreateRenderer(
            window,
            -1,
            SDL_RendererFlags.SDL_RENDERER_ACCELERATED |
            SDL_RendererFlags.SDL_RENDERER_PRESENTVSYNC);

        if (renderer == IntPtr.Zero)
        {
            Console.WriteLine($"There was an issue creating the renderer. {SDL_GetError()}");
        }

        // Set font size and colour
        SDL_ttf.TTF_Init();
        font = SDL_ttf.TTF_OpenFont(@"..\..\..\arial.ttf", 40);
        Console.WriteLine(SDL_ttf.TTF_GetError());
        fontcolor.r = 255;
        fontcolor.g = 0;
        fontcolor.b = 255;
    }

    // Free up dynamically created memory
    public static void CleanUp()
    {
        SDL_FreeSurface(surface);
        SDL_DestroyTexture(message);
        SDL_ttf.TTF_CloseFont(font);
        SDL_ttf.TTF_Quit();
        SDL_DestroyRenderer(renderer);
        SDL_DestroyWindow(window);
        SDL_Quit();
    }

    // Display the given text at the given screen position
    public static void DisplayText(string textToDisplay, int x, int y)
    {
        SDL_Rect msgrect = new();
        msgrect.x = x;
        msgrect.y = y;

        surface = SDL_ttf.TTF_RenderText_Solid(font, textToDisplay, fontcolor);
        message = SDL_CreateTextureFromSurface(renderer, surface);

        // Find displayed size of message's width and height. Use discard "_" for unused parameters.
        SDL_QueryTexture(message, out _, out _, out msgrect.w, out msgrect.h);

        // Blank the rectangle first to get rid of anything already displayed there
        SDL_SetRenderDrawColor(renderer, 0, 0, 0, 0);
        SDL_RenderFillRect(renderer, ref msgrect);
        SDL_UpdateWindowSurface(renderer);

        SDL_RenderCopy(renderer, message, (IntPtr)null, ref msgrect);
        SDL_RenderPresent(renderer);
    }

    public static void DisplayMenu()
    {
        SDL_SetRenderDrawColor(renderer, 0, 0, 0, 255);
        SDL_RenderClear(renderer);
        DisplayText("Dungeon Crawler", 350, 100);
        DisplayText("(S)tart", 445, 200);
        DisplayText("(T)ime Trial", 405, 275);
        DisplayText("(L)eaderboard", 380, 350);
        DisplayText("(Q)uit", 450, 425);
    }

    public static void DisplayNameInput()
    {
        SDL_SetRenderDrawColor(renderer, 0, 0, 0, 255);
        SDL_RenderClear(renderer);
        DisplayText("Congratulations, you set a new highscore", 150, 100);
        DisplayText("Please enter your name: ", 300, 200);
        DisplayText(Program.thisName, 450, 300);
    }

    public static void DisplayLevelEnd()
    {
        SDL_SetRenderDrawColor(renderer, 0, 0, 0, 255);
        SDL_RenderClear(renderer);
        DisplayText("Well Done", 500, 100);
        DisplayText($"Your time: {Program.thisTime}", 500, 200);
        DisplayText($"Best Time: {Program.bestTime}", 500, 250);
        DisplayText("Play again? y/n", 500, 300);
    }

    public static void DisplayLeaderboard()
    {
        SDL_SetRenderDrawColor(renderer, 0, 0, 0, 255);
        SDL_RenderClear(renderer);
        DisplayText("LEADERBOARD", 350, 100);
        DisplayText("Exit (Q)", 50, 750);

        for (int i = 0; i < 5; i++)
        {
            DisplayText(Program.scores[i].time.ToString(), 250, 200 + (i * 50));
            DisplayText(Program.scores[i].name, 500, 200 + (i * 50));
        }
    }

    public static void DisplayTimeTrialMenu()
    {
        SDL_SetRenderDrawColor(renderer, 0, 0, 0, 255);
        SDL_RenderClear(renderer);
        DisplayText("TIME TRIAL", 375, 100);
        DisplayText("Complete as many mazes as possible.", 100, 200);
        DisplayText("You have 3 minutes", 150, 250);
        DisplayText("Proceed? y/n", 300, 300);
    }

    public static void DisplayTimer()
    {
        millisecondsLeft = timeLimitMilliseconds - Program.timer.ElapsedMilliseconds;
        long secondsLeft = millisecondsLeft / 1000;

        Display.DisplayText($"Time: {secondsLeft:D3}", 400, 800);
    }

    public static void DisplayTimeTrialMazeTransition()
    {
        if (Program.timeTrial == true)
        {
            SDL_SetRenderDrawColor(Display.renderer, 0, 0, 0, 255);
            SDL_RenderClear(Display.renderer);
            Display.DisplayText("FASTER!", 415, 300);
            Display.DisplayText($"Mazes Complete: {Cell.mazesComplete}", 345, 400);
            Thread.Sleep(1000);
            Program.PrepareMaze();
        }
    }

    public static void DisplayTimeTrialEnd()
    {
        SDL_SetRenderDrawColor(Display.renderer, 0, 0, 0, 255);
        SDL_RenderClear(Display.renderer);
        Display.DisplayText("TIMES UP", 415, 300);
        Display.DisplayText($"Mazes Complete: {Cell.mazesComplete}", 345, 400);
        DisplayText("Exit (Q)", 50, 750);
    }
}

public class Cell
{
    // Class Variables
    public static int playerLocation = 0;
    public static int exitLocation = (((Program.screenHeight / Program.cellSize) - 1) * (Program.screenWidth / Program.cellSize)) - 1;
    //public static int exitLocation = 1;
    public static List<Cell> cells = new();
    static int border = 2;

    public static int mazesComplete = 0;

    // Instance Variables
    public int cellNumber;

    public int topY;
    public int leftX;
    public int bottomY;
    public int rightX;

    public int topNeighbour;
    public int leftNeighbour;
    public int rightNeighbour;
    public int bottomNeighbour;

    public bool powerUpUsed = false;

    public enum mazeModeEnum { generateMaze, solveMaze }


    public Dictionary<string, bool> joints = new()
    {
        { "top", false },
        { "bottom", false },
        { "left", false },
        { "right", false }
    };

    public static int powerUpSquare;


    public Random rnd = new Random();

    public bool visited = false;
    public bool discovered = false;

    // Constructor
    public Cell(int row, int col, int cellsize, int windowWidth, int windowHeight)
    {
        int numberOfCols = windowWidth / cellsize;

        // Calculate this cell's array position, the top-left cell is 0 and incrementing to the right one row at a time
        cellNumber = col + (row * numberOfCols);

        // Calculate this cell's top-left and bottom-right screen coordinates
        topY = row * cellsize;
        leftX = col * cellsize;
        bottomY = topY + cellsize;
        rightX = leftX + cellsize;

        // Calculate the cell number of the cell above this one, set to -1 if there isn't one
        if (topY == 0)
        {
            topNeighbour = -1;
        }
        else
        {
            topNeighbour = cellNumber - numberOfCols;
        }

        // Calculate the cell number of the cell to the left of this one, set to -1 if there isn't one
        if (leftX == 0)
        {
            leftNeighbour = -1;
        }
        else
        {
            leftNeighbour = cellNumber - 1;
        }

        // Calculate the cell number of the cell below this one, set to -1 if there isn't one
        if (bottomY == windowHeight)
        {
            bottomNeighbour = -1;
        }
        else
        {
            bottomNeighbour = cellNumber + numberOfCols;
        }

        // Calculate the cell number of the cell to the right of this one, set to -1 if there isn't one
        if (rightX == windowWidth)
        {
            rightNeighbour = -1;
        }
        else
        {
            rightNeighbour = cellNumber + 1;
        }
    }

    // Part of the recursive backtracking algorithm - return a list of neighbouring cells that haven't yet been visited
    public List<int> FindUnvisitedNeighbour(mazeModeEnum mazeMode)
    {
        List<int> possibleVisits = new List<int>();
        Func<int, string, bool> func = (i, _) => false;

        if (mazeMode == mazeModeEnum.generateMaze)
        {
            func = (i, _) => cells[i].visited;
        }
        else if (mazeMode == mazeModeEnum.solveMaze)
        {
            func = (_, s) => joints[s];
        }

        if (topNeighbour != -1 && func(topNeighbour, "top") == false)
        {
            possibleVisits.Add(topNeighbour);
        }

        if (bottomNeighbour != -1 && func(bottomNeighbour, "bottom") == false)
        {
            possibleVisits.Add(bottomNeighbour);
        }

        if (leftNeighbour != -1 && func(leftNeighbour, "left") == false)
        {
            possibleVisits.Add(leftNeighbour);
        }

        if (rightNeighbour != -1 && func(rightNeighbour, "right") == false)
        {
            possibleVisits.Add(rightNeighbour);
        }

        return possibleVisits;
    }

    // Create an array of cells to represent the maze's grid
    public static void GenerateGrid(int width, int height, int cellsize)
    {
        int numberOfCols = width / cellsize;
        int numberOfRows = height / cellsize;

        for (int i = 0; i < numberOfRows; i++)
        {
            for (int j = 0; j < numberOfCols; j++)
            {
                Cell.cells.Add(new Cell(i, j, cellsize, width, height));
            }
        }
        Cell.playerLocation = 0;
    }

    public static void GeneratePowerup(Random rnd)
    {
        powerUpSquare = rnd.Next(20, 400);
        //powerUpSquare = 1;
    }

    public static void GenerateDict(Dictionary<Cell, Cell?> cellsDict)
    {
        foreach (var cell in cells)
        {
            cellsDict.Add(cell, null);
        }
    }

    // Breadth-first search algorithm to find the path from the current position (powerup square) to the maze's exit
    public static List<Cell> GenerateMazePath()
    {
        //create dictionary and fill with all cells
        Queue<Cell> queue = new Queue<Cell>();
        Cell currentCell = cells[powerUpSquare];
        queue.Enqueue(currentCell);
        var cellsDict = new Dictionary<Cell, Cell?>();
        GenerateDict(cellsDict);

        while (queue.Count > 0 && queue.Peek() != cells[exitLocation])
        {
            currentCell = queue.Dequeue();
            currentCell.discovered = true;

            var neighbours = currentCell.FindUnvisitedNeighbour(mazeModeEnum.solveMaze);
            foreach (var neighbourIndex in neighbours)
            {
                var neighbour = cells[neighbourIndex];
                if (neighbour.discovered == false)
                {
                    queue.Enqueue(neighbour);
                    cellsDict[neighbour] = currentCell;
                    //neighbours set
                }
            }
        }

        return ReconstructPath(cellsDict);
    }

    public static List<Cell> ReconstructPath(Dictionary<Cell, Cell?> cellsDict)
    {
        var route = new List<Cell>();

        for (var cell = cells[^1]; cell != null; cell = cellsDict[cell])
        {
            route.Add(cell);
        }
        route.Reverse();
        return route;
    }

    public static void ResetMaze()
    {
        for (int i = 0; i < Cell.cells.Count; i++)
        {
            Cell.cells[i].visited = false;
            Cell.cells[i].discovered = false;
            Cell.cells[i].joints["top"] = true;
            Cell.cells[i].joints["bottom"] = true;
            Cell.cells[i].joints["left"] = true;
            Cell.cells[i].joints["right"] = true;
        }
        playerLocation = 0;
    }

    // Use a recursive backtracking algorithm to randomly generate a maze
    public static void GenerateMaze(int thisCell)
    {
        // Randomly generate a cell for the powerup feature
        Random rnd = new Random();
        Cell.GeneratePowerup(rnd);

        Cell.cells[thisCell].visited = true;

        //        Console.WriteLine($"Generate Maze: Cell {thisCell}");

        List<int> neighbours = Cell.cells[thisCell].FindUnvisitedNeighbour(mazeModeEnum.generateMaze);
        var nextCellToVisit = neighbours.Any() ? neighbours[rnd.Next(neighbours.Count)] : -1;

        while (nextCellToVisit != -1)
        {
            if (nextCellToVisit == Cell.cells[thisCell].topNeighbour)
            {
                Cell.cells[thisCell].joints["top"] = false;
                Cell.cells[nextCellToVisit].joints["bottom"] = false;
            }

            else if (nextCellToVisit == Cell.cells[thisCell].bottomNeighbour)
            {
                Cell.cells[thisCell].joints["bottom"] = false;
                Cell.cells[nextCellToVisit].joints["top"] = false;
            }

            else if (nextCellToVisit == Cell.cells[thisCell].leftNeighbour)
            {
                Cell.cells[thisCell].joints["left"] = false;
                Cell.cells[nextCellToVisit].joints["right"] = false;
            }

            else
            {
                Cell.cells[thisCell].joints["right"] = false;
                Cell.cells[nextCellToVisit].joints["left"] = false;
            }

            GenerateMaze(nextCellToVisit);
            neighbours = Cell.cells[thisCell].FindUnvisitedNeighbour(mazeModeEnum.generateMaze);
            nextCellToVisit = neighbours.Any() ? neighbours[rnd.Next(neighbours.Count)] : -1;
        }
    }

    public void Draw(bool highlighted = false)
    {
        var sqre = new SDL_Rect { };

        // Draw inner square, taking account of border width
        if (cellNumber == Cell.exitLocation)
        {
            // Set the colour to red before drawing
            SDL_SetRenderDrawColor(Display.renderer, 255, 0, 0, 255);
        }
        else if (cellNumber == Cell.playerLocation)
        {
            // Set the colour to blue before drawing
            SDL_SetRenderDrawColor(Display.renderer, 0, 0, 255, 255);
        }
        else if (cellNumber == powerUpSquare)
        {
            //Set the colour to yellow before drawing
            if (powerUpUsed)
            {
                SDL_SetRenderDrawColor(Display.renderer, 0, 0, 0, 255);
            }
            else
            {
                SDL_SetRenderDrawColor(Display.renderer, 255, 255, 0, 255);
            }

        }
        else
        {
            // Set the color to black before drawing
            SDL_SetRenderDrawColor(Display.renderer, 0, 0, 0, 255);
        }

        if (highlighted == true)
        {
            SDL_SetRenderDrawColor(Display.renderer, 0, 255, 0, 255);
        }

        sqre.x = leftX + border;
        sqre.y = topY + border;
        sqre.w = rightX - leftX - border;
        sqre.h = bottomY - topY - border;

        // Draw a filled in rectangle.
        SDL_RenderFillRect(Display.renderer, ref sqre);

        // Fill in border where there aren't walls
        SDL_SetRenderDrawColor(Display.renderer, 64, 224, 208, 255);

        if (joints["top"] == true)
        {
            sqre.x = leftX;
            sqre.y = topY;
            sqre.w = rightX - leftX;
            sqre.h = border;

            SDL_RenderFillRect(Display.renderer, ref sqre);
        }

        if (joints["left"] == true)
        {
            sqre.x = leftX;
            sqre.y = topY;
            sqre.w = border;
            sqre.h = bottomY - topY;

            SDL_RenderFillRect(Display.renderer, ref sqre);
        }

        if (joints["right"] == true)
        {
            sqre.x = rightX - border;
            sqre.y = topY;
            sqre.w = border;
            sqre.h = bottomY - topY;

            SDL_RenderFillRect(Display.renderer, ref sqre);
        }

        if (joints["bottom"] == true)
        {
            sqre.x = leftX;
            sqre.y = bottomY - border;
            sqre.w = rightX - leftX;
            sqre.h = border;

            SDL_RenderFillRect(Display.renderer, ref sqre);
        }
    }

    public enum myDirection
    {
        Down, Left, Right, Up
    }

    //Moves the player location to the next cell in the direction pressed, unless there is a wall
    public void Move(myDirection Direction)
    {
        if ((Direction == myDirection.Down) && (joints["bottom"] == false))
        {
            Cell.playerLocation = bottomNeighbour;
        }
        else if ((Direction == myDirection.Left) && (joints["left"] == false))
        {
            Cell.playerLocation = leftNeighbour;
        }
        else if ((Direction == myDirection.Right) && (joints["right"] == false))
        {
            Cell.playerLocation = rightNeighbour;
        }
        else if ((Direction == myDirection.Up) && (joints["top"] == false))
        {
            Cell.playerLocation = topNeighbour;
        }

        Draw();
        Cell.cells[Cell.playerLocation].Draw();
        SDL_RenderPresent(Display.renderer);

        CheckWin();

        CheckPowerUpCollision();
    }


    public void CheckPowerUpCollision()
    {
        List<Cell> route;

        if (Cell.playerLocation == Cell.powerUpSquare)
        {
            if (powerUpUsed == false)
            {
                route = Cell.GenerateMazePath();

                Display.DisplayText("POWER UP USED", 650, 800);
                Program.timer.Stop();

                foreach (var cell in route)
                {
                    cell.Draw(true);
                    SDL_RenderPresent(Display.renderer);
                    Thread.Sleep(50);
                    cell.Draw();
                    SDL_RenderPresent(Display.renderer);
                    powerUpUsed = true;
                }
                Program.timer.Start();
            }
        }
    }

    public void CheckWin()
    {

        if (Cell.playerLocation == Cell.exitLocation)
        {
            if (Program.timeTrial == true)
            {
                mazesComplete++;
                Program.UpdateLeaderboard();
            }

            else
            {
                Program.thisTime = TimeSpan.FromSeconds(Math.Round(DateTime.Now.Subtract(Program.startTime).TotalSeconds));

                if (Program.thisTime < Program.bestTime)
                {
                    Program.bestTime = Program.thisTime;
                }

                Program.UpdateLeaderboard();
            }
        }
    }

    public static void CheckTimeTrialEnd()
    {
        if (Display.millisecondsLeft <= 0)
        {
            Program.timeTrial = false;
            Program.timer.Stop();
            Program.mode = Program.gamemode.leaderboard;
            Display.DisplayTimeTrialEnd();
        }
    }
}
