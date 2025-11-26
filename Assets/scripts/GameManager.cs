using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Handles core gameplay logic and state management for the card-matching game.
/// Adheres to SOLID principles: Single Responsibility (game flow), Open-Closed (easy to extend grid/cards), Liskov, Interface Segregation, Dependency Inversion in method arrangement.
/// </summary>
public class GameManager : MonoBehaviour
{
    // --- CONFIG & PREFABS ---
    public GameObject cardPrefab;                // Card prefab for instantiation (Dependency Injection possibility)
    public Transform playArea;                   // Where cards are instantiated
    public GridLayoutGroup gridLayout;           // Controls grid arrangement
    public bool PlayBtn = false;                 // Grid selection or game start
    public int rows = 5;                         // Default grid rows
    public int cols = 6;                         // Default grid cols
    public List<Sprite> cardFaces;               // List of card face sprites

    // --- GAME STATE ---
    private List<Card> cards = new List<Card>();         // All cards in play
    private List<Card> flippedCards = new List<Card>();  // Currently flipped cards

    public TMPro.TextMeshProUGUI matchesText;    // UI Text for matches display
    public TMPro.TextMeshProUGUI turnsText;      // UI Text for turns display
    private int matchesCount = 0;                // Number of successful matches
    private int turnsCount = 0;                  // Number of turns taken
    private bool isProcessing = false;           // Prevents input during comparison

    // --- AUDIO ---
    public AudioSource audioSource;              // Audio source for game SFX
    public AudioClip flip, match, mismatch, gameOver, StartGame; // Sound clips

    // --- MISMATCHES & UI ---
    private int mismatchCount = 0;               // Current mismatch penalty counter
    public int MAX_MISMATCH = 5;                 // Max allowed mismatches
    private bool gridSelect = false;             // If grid is currently selectable

    public GameObject HomePanel, GamePanel, SidePanel; // UI panels

    private bool isGameActive = false;           // Whether game is ongoing
    private bool isGameOver = false;             // Game over status

    /// <summary>
    /// Unity Start(): Loads progress and initializes UI.
    /// </summary>
    void Start()
    {
        // Load previously saved state if available, else show home
        string json = PlayerPrefs.GetString("gameState", "");
        Debug.Log("Loaded JSON: " + json);

        if (!string.IsNullOrEmpty(json))
        {
            LoadProgress();
            HomePanel.SetActive(false);
            GamePanel.SetActive(true);
            SidePanel.SetActive(true);
        }
        else
        {
            HomePanel.SetActive(true);
            GamePanel.SetActive(false);
            SidePanel.SetActive(false);
        }
        PlaySfx(StartGame);
    }

    /// <summary>
    /// Shows Home UI panel. Follows Single Responsibility.
    /// </summary>
    public void Home()
    {
        HomePanel.SetActive(true);
        SidePanel.SetActive(false);
        GamePanel.SetActive(false);
    }

    /*
    // Uncomment/Use for autosave on quit (SRP)
    // void OnApplicationQuit()
    // {
    //     SaveProgress();
    // }
    */

    /// <summary>
    /// Saves current game state to PlayerPrefs. Encapsulation used for game data.
    /// </summary>
    public void SaveProgress()
    {
        if (!isGameActive || isGameOver)
            return; // Do not save if not active or over

        GameStateData data = new GameStateData
        {
            rows = rows,
            cols = cols,
            matchesCount = matchesCount,
            turnsCount = turnsCount,
            cardStates = cards.Select(card => new CardState
            {
                index = card.cardIndex,
                symbolName = card.frontImage.sprite.name,
                isMatched = !card.gameObject.activeSelf
            }).ToList()
        };

        string json = JsonUtility.ToJson(data);
        PlayerPrefs.SetString("gameState", json);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Loads game progress from PlayerPrefs, restoring all card and match data.
    /// </summary>
    public void LoadProgress()
    {
        isGameActive = true;
        string json = PlayerPrefs.GetString("gameState", "");
        if (string.IsNullOrEmpty(json))
        {
            // New game flow
            matchesCount = 0;
            turnsCount = 0;
            CreateCards();
        }
        else
        {
            GameStateData data = JsonUtility.FromJson<GameStateData>(json);
            rows = data.rows;
            cols = data.cols;
            matchesCount = data.matchesCount;
            turnsCount = data.turnsCount;
            CreateCardsFromState(data.cardStates);
        }
        SetupDynamicGrid();
        UpdateMatches();
        UpdateTurns();
    }

    /// <summary>
    /// Plays the requested audio clip, decoupled from core logic for single responsibility.
    /// </summary>
    void PlaySfx(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    /// <summary>
    /// Creates cards from provided saved state, restoring matches and listeners.
    /// </summary>
    public void CreateCardsFromState(List<CardState> savedCards)
    {
        foreach (var card in cards)
            Destroy(card.gameObject);
        cards.Clear();

        for (int i = 0; i < savedCards.Count; i++)
        {
            GameObject cardObj = Instantiate(cardPrefab, playArea);
            Card card = cardObj.GetComponent<Card>();
            card.cardIndex = savedCards[i].index;
            Sprite symbolSprite = cardFaces.FirstOrDefault(s => s.name == savedCards[i].symbolName);
            card.frontImage.sprite = symbolSprite;
            if (savedCards[i].isMatched)
                cardObj.SetActive(false);

            Button btn = cardObj.GetComponent<Button>();
            int safeIndex = i;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => CardClicked(safeIndex));
            cards.Add(card);
        }
    }

    /// <summary>
    /// Creates a shuffled grid of cards (SRP: only creation logic)
    /// </summary>
    void CreateCards()
    {
        foreach (var card in cards)
            Destroy(card.gameObject);
        cards.Clear();

        List<Sprite> facesList = new List<Sprite>();
        int pairs = (rows * cols) / 2;
        for (int i = 0; i < pairs; i++)
        {
            facesList.Add(cardFaces[i]);
            facesList.Add(cardFaces[i]);
        }
        Shuffle(facesList);

        for (int i = 0; i < rows * cols; i++)
        {
            GameObject cardObj = Instantiate(cardPrefab, playArea);
            Card card = cardObj.GetComponent<Card>();
            card.frontImage.sprite = facesList[i];
            card.cardIndex = i;
            Button btn = cardObj.GetComponent<Button>();
            int safeIndex = i;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => CardClicked(safeIndex));
            cards.Add(card);
        }
        SaveProgress();
    }

    /// <summary>
    /// Handles user's card click. Follows Encapsulation and SRP.
    /// </summary>
    void CardClicked(int index)
    {
        if (isProcessing) return;

        Card clicked = cards[index];
        if (clicked.isFlipped || flippedCards.Count == 2) return;

        clicked.Flip();
        PlaySfx(flip);
        flippedCards.Add(clicked);

        if (flippedCards.Count == 2)
        {
            turnsCount++;
            UpdateTurns();
            isProcessing = true;
            Invoke("CheckMatch", 0.6f);
        }
    }

    /// <summary>
    /// Triggers game over logic, UI and PlayerPrefs reset.
    /// </summary>
    void GameOver()
    {
        isGameOver = true;
        PlayerPrefs.DeleteKey("gameState");
        PlayerPrefs.DeleteAll();

        gridSelect = false;
        isProcessing = false;

        PlaySfx(gameOver);

        matchesCount = 0;
        turnsCount = 0;
        mismatchCount = 0;
        UpdateMatches();
        UpdateTurns();

        foreach (var card in cards)
            Destroy(card.gameObject);
        cards.Clear();
        flippedCards.Clear();

        HomePanel.SetActive(true);
        SidePanel.SetActive(false);
        GamePanel.SetActive(false);
    }

    /// <summary>
    /// Sets grid layout based on user choice. Open/Closed principle enabled for future extension.
    /// </summary>
    public void GridSet(int i)
    {
        if (i == 0)
        {
            gridSelect = true;
            rows = 2; cols = 2;
            gridLayout.constraintCount = cols;
            PlayerPrefs.DeleteKey("gameState");
        }
        else if (i == 1)
        {
            gridSelect = true;
            rows = 2; cols = 3;
            gridLayout.constraintCount = cols;
            PlayerPrefs.DeleteKey("gameState");
        }
        else if (i == 2)
        {
            gridSelect = true;
            rows = 5; cols = 6;
            gridLayout.constraintCount = cols;
            PlayerPrefs.DeleteKey("gameState");
        }
    }

    /// <summary>
    /// Starts the game, handles UI transitions and initial grid setup.
    /// </summary>
    public void PlayGame()
    {
        isGameActive = true;
        gridSelect = false;

        HomePanel.SetActive(false);
        SidePanel.SetActive(true);
        GamePanel.SetActive(true);

        LoadProgress();
        SetupDynamicGrid();
        UpdateMatches();
        UpdateTurns();
        SaveProgress();
    }

    /// <summary>
    /// Checks for card match logic, handles state update and win/restart condition.
    /// </summary>
    void CheckMatch()
    {
        Card c1 = flippedCards[0];
        Card c2 = flippedCards[1];

        if (c1.frontImage.sprite == c2.frontImage.sprite)
        {
            matchesCount++;
            UpdateMatches();
            PlaySfx(match);
            c1.GetComponent<Button>().interactable = false;
            c2.GetComponent<Button>().interactable = false;
            c1.frontImage.enabled = false;
            c1.backImage.enabled = false;
            c2.frontImage.enabled = false;
            c2.backImage.enabled = false;
            c1.gameObject.SetActive(false);
            c2.gameObject.SetActive(false);
        }
        else
        {
            PlaySfx(mismatch);
            c1.Flip();
            c2.Flip();
            mismatchCount++;
            if (mismatchCount >= MAX_MISMATCH)
            {
                GameOver();
                return;
            }
        }

        flippedCards.Clear();
        isProcessing = false;
        SaveProgress();

        // WIN/RESTART Condition
        if (matchesCount == (rows * cols) / 2)
        {
            Invoke("RestartGame", 1.0f); // Delay for showing final match
        }
    }

    /// <summary>
    /// Resets game state and starts a new game.
    /// </summary>
    void RestartGame()
    {
        mismatchCount = 0;
        HomePanel.SetActive(false);
        SidePanel.SetActive(true);
        GamePanel.SetActive(true);

        foreach (var card in cards)
            if (card != null)
                Destroy(card.gameObject);

        cards.Clear();
        flippedCards.Clear();
        matchesCount = 0;
        turnsCount = 0;

        UpdateMatches();
        UpdateTurns();
        CreateCards();
    }

    /// <summary>
    /// Updates GridLayoutGroup configuration for responsive grid.
    /// </summary>
    void SetupDynamicGrid()
    {
        GridLayoutGroup grid = playArea.GetComponent<GridLayoutGroup>();
        RectTransform playAreaRT = playArea.GetComponent<RectTransform>();
        LayoutRebuilder.ForceRebuildLayoutImmediate(playAreaRT);

        float paddingX = grid.padding.left + grid.padding.right;
        float paddingY = grid.padding.top + grid.padding.bottom;

        float availableWidth = playAreaRT.rect.width - paddingX;
        float availableHeight = playAreaRT.rect.height - paddingY;

        float spacingX = Mathf.Clamp(availableWidth * 0.015f, 8f, 30f);
        float spacingY = Mathf.Clamp(availableHeight * 0.015f, 8f, 30f);

        float cellWidth = (availableWidth - (spacingX * (cols - 1))) / cols;
        float cellHeight = (availableHeight - (spacingY * (rows - 1))) / rows;

        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = cols;
        grid.cellSize = new Vector2(cellWidth, cellHeight);
        grid.spacing = new Vector2(spacingX, spacingY);
        grid.childAlignment = TextAnchor.MiddleCenter;
    }

    /// <summary>
    /// Handles device UI resize and grid update (SRP).
    /// </summary>
    void OnRectTransformDimensionsChange()
    {
        if (playArea != null && cards.Count > 0)
            Invoke("SetupDynamicGrid", 0.05f);
    }

    /// <summary>
    /// Updates matches display UI (SRP).
    /// </summary>
    void UpdateMatches()
    {
        if (matchesText != null)
            matchesText.text = matchesCount.ToString();
    }

    /// <summary>
    /// Updates turns display UI (SRP).
    /// </summary>
    void UpdateTurns()
    {
        if (turnsText != null)
            turnsText.text = turnsCount.ToString();
    }

    /// <summary>
    /// Shuffle helper (SRP, utility function).
    /// </summary>
    void Shuffle(List<Sprite> list)
    {
        for (int i = 0; i < list.Count; i++)
        {
            Sprite temp = list[i];
            int rand = Random.Range(i, list.Count);
            list[i] = list[rand];
            list[rand] = temp;
        }
    }

    /// <summary>
    /// Serializable card state for persistence (encapsulation of card).
    /// </summary>
    [System.Serializable]
    public class CardState
    {
        public int index;
        public string symbolName;
        public bool isMatched;
    }

    /// <summary>
    /// Serializable game state for persistence (encapsulation of game progress).
    /// </summary>
    [System.Serializable]
    public class GameStateData
    {
        public int rows;
        public int cols;
        public int matchesCount;
        public int turnsCount;
        public List<CardState> cardStates;
    }
}
