using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class FruitMemoryManager : MonoBehaviour
{
    [Header("UI: General")]
    public TextMeshProUGUI timerText;       // ตัวหนังสือบอกเวลาหลัก 10 นาที
    public GameObject summaryPanel;
    public TextMeshProUGUI summaryText;

    [Header("UI: Instructions")]
    public GameObject instructionPanel;     // หน้าต่างอธิบายวิธีเล่น

    [Header("UI: Memorize Phase (แถบแนวนอน)")]
    public GameObject memorizePanel;
    public Image[] memorizeImages;
    public TextMeshProUGUI memorizeCountdownText; // ตัวเลขนับถอยหลัง 8 วิ

    [Header("UI: Play Phase (ปุ่มและแถบแนวตั้ง)")]
    public GameObject playPanel;
    public Image[] choiceFruitImages;
    public Image[] choiceButtons;
    public Image[] answerCenterImages;

    [Header("Game Assets")]
    public Sprite[] availableFruitSprites;

    [Header("Settings")]
    public float totalGameTime = 600f;      // 10 นาที
    public float memorizeTime = 8f;         // เวลาให้จำ 8 วินาที

    private float timeLeft;
    private bool isGameActive = false;
    private bool isPlayPhase = false;

    // ตัวแปรเก็บสถิติ
    private float totalWeightStomped = 0;
    private int correctCount = 0;  // นับจำนวนที่กดถูก
    private int wrongCount = 0;    // นับจำนวนที่กดผิด

    private List<int> currentSequence = new List<int>();
    private int currentStep = 0;

    void Start()
    {
        timeLeft = totalGameTime;

        // ซ่อนทุกหน้าจอ และเปิดเฉพาะหน้าอธิบายวิธีเล่น
        summaryPanel.SetActive(false);
        playPanel.SetActive(false);
        memorizePanel.SetActive(false);
        instructionPanel.SetActive(true);

        isGameActive = false; // เกมยังไม่เริ่มจนกว่าจะกด OK
    }

    // ฟังก์ชันนี้จะถูกเรียกเมื่อกดปุ่ม OK
    public void StartGameAfterInstructions()
    {
        instructionPanel.SetActive(false); // ปิดหน้าอธิบาย
        isGameActive = true;               // เริ่มเกม
        StartCoroutine(StartNewRound());
    }

    void Update()
    {
        // เวลาหลัก 10 นาที จะเดินตลอดเวลาที่ isGameActive เป็น true
        if (isGameActive)
        {
            timeLeft -= Time.deltaTime;

            if (timeLeft <= 0)
            {
                timeLeft = 0;
                EndGame();
            }

            int minutes = Mathf.FloorToInt(timeLeft / 60);
            int seconds = Mathf.FloorToInt(timeLeft % 60);
            if (timerText != null) timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);

            // =========================================================
            // ระบบรองรับปุ่มเหยียบฮาร์ดแวร์ (หรือเล่นผ่านคีย์บอร์ด)
            // =========================================================

            // ปุ่มที่ 1 (ซ้ายสุด) -> กด Q หรือ ลูกศรซ้าย
            if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.LeftArrow))
            {
                OnFruitButtonPressed(0);
            }

            // ปุ่มที่ 2 -> กด W หรือ ลูกศรบน
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            {
                OnFruitButtonPressed(1);
            }

            // ปุ่มที่ 3 -> กด A หรือ ลูกศรล่าง
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.DownArrow))
            {
                OnFruitButtonPressed(2);
            }

            // ปุ่มที่ 4 (ขวาสุด) -> กด S หรือ ลูกศรขวา
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                OnFruitButtonPressed(3);
            }
        }
    }

    IEnumerator StartNewRound()
    {
        if (timeLeft <= 0) yield break; // ป้องกันการเริ่มรอบใหม่ถ้าเวลาหมด

        isPlayPhase = false;
        playPanel.SetActive(false);
        memorizePanel.SetActive(true);
        currentStep = 0;

        List<Sprite> roundFruits = new List<Sprite>();
        List<Sprite> tempAvailable = new List<Sprite>(availableFruitSprites);
        for (int i = 0; i < 4; i++)
        {
            int rnd = Random.Range(0, tempAvailable.Count);
            roundFruits.Add(tempAvailable[rnd]);
            tempAvailable.RemoveAt(rnd);
        }

        for (int i = 0; i < 4; i++)
        {
            choiceFruitImages[i].sprite = roundFruits[i];
            choiceButtons[i].color = Color.white;
        }

        currentSequence.Clear();
        for (int i = 0; i < 5; i++)
        {
            int rndButtonIndex = Random.Range(0, 4);
            currentSequence.Add(rndButtonIndex);

            memorizeImages[i].sprite = roundFruits[rndButtonIndex];
            answerCenterImages[i].gameObject.SetActive(false);
        }

        // นับถอยหลังช่วงให้จำ 8 วินาที โดยไม่หยุดเวลาหลัก
        float memTimeLeft = memorizeTime;
        while (memTimeLeft > 0)
        {
            if (timeLeft <= 0) yield break; // ดักไว้เผื่อเวลาหลักหมดตอนกำลังจำ

            if (memorizeCountdownText != null)
            {
                memorizeCountdownText.text = Mathf.CeilToInt(memTimeLeft).ToString();
            }
            memTimeLeft -= Time.deltaTime;
            yield return null;
        }

        memorizePanel.SetActive(false);
        playPanel.SetActive(true);
        isPlayPhase = true;
    }

    // =========================================================
    // ส่วนที่เพิ่มและคอมเมนต์สำหรับค่าน้ำหนัก
    // =========================================================

    // ฟังก์ชันใหม่: รองรับค่าน้ำหนักจริงจากฮาร์ดแวร์
    public void OnHardwarePressed(int buttonIndex, float realWeight)
    {
        if (!isGameActive || !isPlayPhase) return;

        // 👉 เอาน้ำหนักจริงจากฮาร์ดแวร์มาบวกสะสมที่นี่
        totalWeightStomped += realWeight;

        if (buttonIndex == currentSequence[currentStep])
        {
            // ตอบถูก
            correctCount++;
            StartCoroutine(FlashButtonColor(buttonIndex, Color.green));

            answerCenterImages[currentStep].sprite = choiceFruitImages[buttonIndex].sprite;
            answerCenterImages[currentStep].gameObject.SetActive(true);

            currentStep++;

            if (currentStep >= 5)
            {
                isPlayPhase = false;
                StartCoroutine(WaitAndStartNextRound());
            }
        }
        else
        {
            // ตอบผิด
            wrongCount++;
            StartCoroutine(FlashButtonColor(buttonIndex, Color.red));
        }
    }

    // ฟังก์ชันเดิม (คอมเมนต์โค้ดสุ่มน้ำหนักเก่าเก็บไว้)
    public void OnFruitButtonPressed(int buttonIndex)
    {
        /* 
        // --- โค้ดสุ่มน้ำหนักแบบเดิม (เก็บไว้ดูเป็นตัวอย่าง) ---
        if (!isGameActive || !isPlayPhase) return;

        totalWeightStomped += Random.Range(30f, 60f); // แบบสุ่มเดิม

        if (buttonIndex == currentSequence[currentStep])
        {
            correctCount++;
            StartCoroutine(FlashButtonColor(buttonIndex, Color.green));

            answerCenterImages[currentStep].sprite = choiceFruitImages[buttonIndex].sprite;
            answerCenterImages[currentStep].gameObject.SetActive(true);

            currentStep++;

            if (currentStep >= 5)
            {
                isPlayPhase = false;
                StartCoroutine(WaitAndStartNextRound());
            }
        }
        else
        {
            wrongCount++;
            StartCoroutine(FlashButtonColor(buttonIndex, Color.red));
        }
        */

        // สำหรับการคลิกเมาส์ในจอ ให้เรียกใช้ฟังก์ชันฮาร์ดแวร์โดยสุ่มน้ำหนักสำรองไปก่อน
        OnHardwarePressed(buttonIndex, Random.Range(30f, 60f));
    }

    // =========================================================

    IEnumerator FlashButtonColor(int index, Color flashColor)
    {
        choiceButtons[index].color = flashColor;
        yield return new WaitForSeconds(0.4f);
        choiceButtons[index].color = Color.white;
    }

    IEnumerator WaitAndStartNextRound()
    {
        yield return new WaitForSeconds(1.5f);
        StartCoroutine(StartNewRound());
    }

    void EndGame()
    {
        isGameActive = false;
        StopAllCoroutines();

        // 1. ซ่อนกระดานเล่นและกระดานจำภาพทั้งหมด
        if (playPanel != null) playPanel.SetActive(false);
        if (memorizePanel != null) memorizePanel.SetActive(false);

        // 2. ซ่อนตัวเลขนับเวลาด้านบน
        if (timerText != null) timerText.gameObject.SetActive(false);

        // 3. เปิดหน้าสรุปผล
        if (summaryPanel != null) summaryPanel.SetActive(true);

        // สรุปผลตอนท้าย แสดงคะแนนถูกและผิด
        if (summaryText != null)
        {
            summaryText.text = $"Total Exercise: {totalWeightStomped:N0} kg-force\n" +
                               $"Correct: {correctCount} | Wrong: {wrongCount}\n" +
                               $"Time Played: {totalGameTime / 60} Mins";
        }
    }

    public void GoToHome()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }
}