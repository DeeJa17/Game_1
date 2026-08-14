using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class MoleGameManager : MonoBehaviour
{
    [Header("UI: General")]
    public TextMeshProUGUI timerText;
    public GameObject summaryPanel;
    public TextMeshProUGUI summaryText;
    public GameObject instructionPanel;

    [Header("UI: Game Elements")]
    public Image[] moleImages;
    public Sprite normalMoleSprite;
    public Sprite hitMoleSprite;

    [Header("Settings")]
    public float totalGameTime = 600f;

    [Header("Random Time Settings")]
    public float minStayTime = 1.0f;
    public float maxStayTime = 2.5f;
    public float minWaitTime = 0.3f;
    public float maxWaitTime = 1.2f;

    private float timeLeft;
    private bool isGameActive = false;
    private float totalWeightStomped = 0;
    private int score = 0;

    void Start()
    {
        summaryPanel.SetActive(false);
        isGameActive = false;

        if (moleImages != null)
        {
            foreach (var mole in moleImages)
            {
                if (mole != null) mole.gameObject.SetActive(false);
            }
        }

        if (instructionPanel != null)
        {
            instructionPanel.SetActive(true);
        }
        else
        {
            StartGameAfterInstructions();
        }
    }

    public void StartGameAfterInstructions()
    {
        if (instructionPanel != null) instructionPanel.SetActive(false);

        timeLeft = totalGameTime;
        score = 0;
        totalWeightStomped = 0;
        isGameActive = true;

        StartCoroutine(MoleSpawner());
    }

    void Update()
    {
        if (isGameActive)
        {
            // 1. ระบบเวลานับถอยหลัง
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0)
            {
                timeLeft = 0;
                EndGame();
            }

            int minutes = Mathf.FloorToInt(timeLeft / 60);
            int seconds = Mathf.FloorToInt(timeLeft % 60);
            if (timerText != null) timerText.text = string.Format("  {0:00}:{1:00}", minutes, seconds);

            // =========================================================
            // 2. ระบบรองรับปุ่มเหยียบฮาร์ดแวร์ (หรือเล่นผ่านคีย์บอร์ด)
            // =========================================================

            // หลุม 0 (บนซ้าย) -> กด Q หรือ ลูกศรซ้าย
            if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.LeftArrow))
            {
                OnMoleStomped(0);
            }

            // หลุม 1 (บนขวา) -> กด W หรือ ลูกศรบน
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            {
                OnMoleStomped(1);
            }

            // หลุม 2 (ล่างซ้าย) -> กด A หรือ ลูกศรล่าง
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.DownArrow))
            {
                OnMoleStomped(2);
            }

            // หลุม 3 (ล่างขวา) -> กด S หรือ ลูกศรขวา
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                OnMoleStomped(3);
            }
        }
    }

    IEnumerator MoleSpawner()
    {
        yield return new WaitForSeconds(1f);

        if (moleImages == null || moleImages.Length == 0)
        {
            Debug.LogError("แจ้งเตือน: ลืมใส่รูปตุ๋นในช่อง Mole Images");
            yield break;
        }

        while (isGameActive)
        {
            int randomHole = Random.Range(0, moleImages.Length);

            if (moleImages[randomHole] != null)
            {
                moleImages[randomHole].sprite = normalMoleSprite;
                moleImages[randomHole].gameObject.SetActive(true);
            }

            float currentStayTime = Random.Range(minStayTime, maxStayTime);

            float timer = 0;
            while (timer < currentStayTime && moleImages[randomHole].sprite == normalMoleSprite && isGameActive)
            {
                timer += 0.1f;
                yield return new WaitForSeconds(0.1f);
            }

            if (moleImages[randomHole] != null && moleImages[randomHole].sprite == normalMoleSprite)
            {
                moleImages[randomHole].gameObject.SetActive(false);
            }

            float currentWaitTime = Random.Range(minWaitTime, maxWaitTime);
            yield return new WaitForSeconds(currentWaitTime);
        }
    }

    // ฟังก์ชันเดิม (เก็บไว้ดูเป็นคอมเมนต์เทียบเคียง)
    /*
    public void OnMoleStomped(int holeIndex)
    {
        if (!isGameActive) return;

        if (moleImages.Length > holeIndex && moleImages[holeIndex] != null && moleImages[holeIndex].gameObject.activeSelf)
        {
            if (moleImages[holeIndex].sprite == hitMoleSprite) return; 

            score++;
            totalWeightStomped += Random.Range(30f, 60f); // แบบสุ่มเดิม
            
            StartCoroutine(ShowHitEffect(holeIndex));
        }
    }
    */

    // ฟังก์ชันใหม่: รองรับการรับค่าน้ำหนักจริงจากฮาร์ดแวร์ (ผ่าน Script HardwareSerialReceiver)
    public void OnHardwareStomped(int holeIndex, float realWeight)
    {
        if (!isGameActive) return;

        if (moleImages.Length > holeIndex && moleImages[holeIndex] != null && moleImages[holeIndex].gameObject.activeSelf)
        {
            if (moleImages[holeIndex].sprite == hitMoleSprite) return;

            score++;

            // ?? เอาน้ำหนักจริงที่อ่านค่ามาจาก Load Cell มาบวกสะสมที่นี่!
            totalWeightStomped += realWeight;

            // (หมายเหตุ: ถ้าช่วงทดสอบยังไม่ได้ต่อฮาร์ดแวร์ แล้วอยากให้มันสุ่มสำรองไปก่อน 
            // สามารถสลับมาเปิดใช้บรรทัดล่างนี้แทนชั่วคราวได้ครับ)
            // totalWeightStomped += Random.Range(30f, 60f); 

            StartCoroutine(ShowHitEffect(holeIndex));
        }
    }

    // (แถม) เผื่อกรณีผู้เล่นคลิกเมาส์ปกติบนจอใน Unity จะได้ยังกดเล่นได้เหมือนเดิมครับ
    public void OnMoleStomped(int holeIndex)
    {
        // ถ้าใช้เคลิกปกติ จะให้ใช้น้ำหนักจำลองหรือน้ำหนักมาตรฐานแทนก็ได้ครับ
        OnHardwareStomped(holeIndex, Random.Range(30f, 60f));
    }

    IEnumerator ShowHitEffect(int index)
    {
        moleImages[index].sprite = hitMoleSprite;
        yield return new WaitForSeconds(0.4f);

        if (moleImages[index].sprite == hitMoleSprite)
        {
            moleImages[index].gameObject.SetActive(false);
        }
    }

    void EndGame()
    {
        isGameActive = false;
        StopAllCoroutines();

        // 1. ซ่อนรูปตุ๋นทั้งหมด
        if (moleImages != null)
        {
            foreach (var mole in moleImages)
            {
                if (mole != null) mole.gameObject.SetActive(false);
            }
        }

        // 2. ซ่อนตัวเลขนับเวลาด้านบน
        if (timerText != null) timerText.gameObject.SetActive(false);

        // 3. เปิดหน้าสรุปผล
        summaryPanel.SetActive(true);
        if (summaryText != null)
        {
            summaryText.text = $"successful Mole: {score} \n" +
                               $"Total Exercise: {totalWeightStomped:N0} kg-force";
        }
    }

    public void GoToHome()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }
}