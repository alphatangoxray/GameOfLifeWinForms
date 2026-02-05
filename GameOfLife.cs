namespace GameOfLife;

public class GameOfLife {
    private readonly Seeds Seeds;
    private Seed? CurrentSeed;
    public int RandomSeedPercentAlive = 20;

    public bool[,] CurrentGeneration { get; protected set; }
    public int Rows { get; protected set; }
    public int Cols { get; protected set; }
    public int Generation { get; protected set; }

    public string CurrentSeedName {
        get { return CurrentSeed?.Name ?? "Random"; }
    }
    
    public GameOfLife() {
        CurrentGeneration = new bool[1,1];
        Seeds = new Seeds();
    }

    public void SetResolution(int rows, int cols) {
        Rows = rows;
        Cols = cols;
        CurrentGeneration = new bool[rows,cols];
    }

    public void Randomize() {
        Random rnd = new();
        for (int i=0; i<Rows; i++)
        for (int j=0; j<Cols; j++) {
            CurrentGeneration[i,j] = rnd.Next(1,101) < RandomSeedPercentAlive;
        }
        Generation = 0;
        CurrentSeed = null;
    }

    public void Initialize(string seed_name) {
        if (seed_name.Equals("Random")) {
            Randomize();
            return;
        }
        else {
            this.Initialize(Seeds.GetSeed(seed_name));    
        }
    }

    public void Initialize(Seed seed) {
        try {
            this.SetPattern(seed.Pattern);
            CurrentSeed = seed;
            Generation = 0;
        } catch {}
    }

    private void SetPattern(string[] pattern) {
        CurrentGeneration = new bool[Rows,Cols];  //reset to all dead
        int r = Rows / 2 - pattern.Length / 2;  //center vertically
        int c = Cols / 2 - pattern.Max(x => x.Length) / 2; //center horizontally
        for (int i=0; i<pattern.Length; i++) {
            for (int j=0; j<pattern[i].Length; j++) {
                if (pattern[i][j] == '1') {
                    CurrentGeneration[r+i, c+j] = true;
                }
            }
        }
    }

    public byte GetNeighbors(int row, int col) {
        /* Neighbor bit mapping:
        _____________
        | 1 | 2 | 4 |
        |---|---|---|
        | 8 |   |16 |
        |---|---|---|
        |32 |64 |128|
        -------------
        */
        byte neighbors = 0;
        byte bit = 1;
        for (int x=-1; x<=1; x++) 
        for (int y=-1; y<=1; y++) {
            if (row+x<0 || row+x>Rows-1) continue;
            if (col+y<0 || col+y>Cols-1) continue;
            if (x==0 && y==0) continue;
            if (CurrentGeneration[row+x, col+y]) neighbors |= bit;
            bit <<= 1;
        }
        return neighbors;
    }

    public void NextGeneration() {
        var NextGen = new bool[Rows,Cols];
        for (int row=1; row<Rows-1; row++)
        for (int col=1; col<Cols-1; col++) {
            var alive = 0;
            for (var x=-1; x<=1; x++) {
                for (var y=-1; y<=1; y++) {
                    if (CurrentGeneration[row+x, col+y]) alive++;
                }
            }
            var current = CurrentGeneration[row,col];
            if (current) alive -=1;

            if (current && alive < 2) {
                NextGen[row,col] = false;
            }
            else if (current && alive > 3) {
                NextGen[row,col] = false;
            }
            else if (!current && alive ==3) {
                NextGen[row,col] = true;
            }
            else {
                NextGen[row,col] = current;
            }
        }

        CurrentGeneration = NextGen;
        Generation++;

        //If we've reached MaxGenerations, reset pattern
        if (CurrentSeed != null) {
            if (CurrentSeed.MaxGenerations < Generation) {
                Initialize(CurrentSeed);
            }
        }
        else if (Generation > 5000) {
            Randomize();
        }

    }

    public string[] GetSeedNames() {
        var names = Seeds.GetNames().Prepend("Random").ToArray();
        return names;
    }

}