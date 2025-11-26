using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

public class GameManager : MonoBehaviour
{
    public GameObject cardPrefab;
    public Transform playArea;
    public GridLayoutGroup gridLayout;
    public bool PlayBtn=false;
    public int rows = 5;
    public int cols = 6;
    public List<Sprite> cardFaces;

    private List<Card> cards = new List<Card>();
    private List<Card> flippedCards = new List<Card>();

    public TMPro.TextMeshProUGUI matchesText;
    public TMPro.TextMeshProUGUI turnsText;
    private int matchesCount = 0;
    private int turnsCount = 0;
    private bool isProcessing = false;

    public AudioSource audioSource;
    public AudioClip flip;
    public AudioClip match;
    public AudioClip mismatch;
    public AudioClip gameOver;
    public AudioClip StartGame;

    private int mismatchCount = 0;
    public int MAX_MISMATCH = 5;
    private bool gridSelect = false;
    public GameObject HomePanel;
    public GameObject GamePanel;
    public GameObject SidePanel;

    private bool isGameActive = false;

    private bool isGameOver = false;

    void Start()
    {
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

    public void Home()
    {
        HomePanel.SetActive(true);
        SidePanel.SetActive(false);
        GamePanel.SetActive(false);
    }

    //void OnApplicationQuit()
    //{
        
    //    SaveProgress();
    //}
    public void SaveProgress()
    {
        if (!isGameActive)
            return;
        if (isGameOver)
        {
            return; // Do not save if the game is over
        }
        GameStateData data = new GameStateData();
        data.rows = rows;
        data.cols = cols;
        data.matchesCount = matchesCount;
        data.turnsCount = turnsCount;
        data.cardStates = cards.Select(card => new CardState
        {
            index = card.cardIndex,
            symbolName = card.frontImage.sprite.name,
            isMatched = !card.gameObject.activeSelf
        }).ToList();

        string json = JsonUtility.ToJson(data);
        //if (!string.IsNullOrEmpty(json))
        //{
        //    JObject objectnew = JObject.Parse(json);
        //   int CardsMatch = int.Parse(objectnew.GetValue("matchesCount").ToString());
        //    if (CardsMatch!=0)
        //    {
               
                PlayerPrefs.SetString("gameState", json);
                PlayerPrefs.Save();
            //}
           
        //}
        
    }


    public void LoadProgress()
    {
        isGameActive = true;
        string json = PlayerPrefs.GetString("gameState", "");
        if (string.IsNullOrEmpty(json))
        {
            //// New game flow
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

    void PlaySfx(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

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


    void CreateCards()
    {
        // PURANE CARDS CLEAR KARO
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


    void GameOver()
    {
        isGameOver = true;
        PlayerPrefs.DeleteKey("gameState");
        PlayerPrefs.DeleteAll();
        gridSelect = false;
        isProcessing=false;
        // Sound
        PlaySfx(gameOver);

        // Clear UI stats
        matchesCount = 0;
        turnsCount = 0;
        mismatchCount = 0;
        UpdateMatches();
        UpdateTurns();

        // Clear PlayerPrefs
       

        // Destroy cards/grid
        foreach (var card in cards)
            Destroy(card.gameObject);
        cards.Clear();
        flippedCards.Clear();

        HomePanel.SetActive(true);
        SidePanel.SetActive(false);
        GamePanel.SetActive(false);
    }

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
        else if(i == 2)
        {
            gridSelect = true;
            rows = 5; cols = 6;
            gridLayout.constraintCount = cols;
            PlayerPrefs.DeleteKey("gameState");

        }

    }


    public void PlayGame()
    {
        isGameActive = true;
        if (gridSelect)
        {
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
        else
        {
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
    }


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
            mismatchCount++; // MISMATCH increase

            // GAME OVER CHECK
            if (mismatchCount >= MAX_MISMATCH)
            {
                GameOver();
                return; // Do not continue further if game over
            }
        }
        flippedCards.Clear();
        isProcessing = false;

        SaveProgress(); 
        // **Check win/restart condition**
        if (matchesCount == (rows * cols) / 2)
        {
            Invoke("RestartGame", 1.0f); // 1 sec delay to show last match
        }
    }




    void RestartGame()
    {
        mismatchCount = 0;
        HomePanel.SetActive(false);
        SidePanel.SetActive(true);
        GamePanel.SetActive(true);
        foreach (var card in cards)
        {
            if (card != null)
                Destroy(card.gameObject);
        }
        cards.Clear();
        flippedCards.Clear();

        matchesCount = 0;
        turnsCount = 0;
        UpdateMatches();
        UpdateTurns();

        CreateCards();
    }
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
    void OnRectTransformDimensionsChange()
    {
        if (playArea != null && cards.Count > 0)
        {
            Invoke("SetupDynamicGrid", 0.05f);
        }
    }

    void UpdateMatches()
    {
        if (matchesText != null)
            matchesText.text = matchesCount.ToString();
    }

    void UpdateTurns()
    {
        if (turnsText != null)
            turnsText.text = turnsCount.ToString();
    }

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

    [System.Serializable]
    public class CardState
    {
        public int index;
        public string symbolName;
        public bool isMatched;
    }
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
