using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class MathGameManager : MonoBehaviour
{
    [Header("UI: General")]
    public TextMeshProUGUI timerText;
    public TextMeshProUGUI questionCountText;
    public GameObject summaryPanel;
    public TextMeshProUGUI summaryText;
    public GameObject instructionPanel;

    [Header("UI: Game Elements")]
    public GameObject[] flowers;          // รูปดอกไม้ทั้งหมดที่มี (เช่น 9 ดอก)
    public TextMeshProUGUI[] answerTexts; // ตัวหนังสือตัวเลขบนปุ่มทั้ง 4
    public Image[] choiceButtons;         // ตัวกรอบปุ่ม (ไว้เปลี่ยนสีเขียว/แดง)

    [Header("Settings")]
    public int totalQuestions = 10;       // จำนวนข้อทั้งหมด

    private float timeSpent = 0f;         // จับเวลาว่าใช้เวลาไปเท่าไหร่
    private bool isGameActive = false;

    private int currentQuestion = 1;
    private int currentAnswer = 0;        // คำตอบที่ถูกต้องของข้อปัจจุบัน

    // สถิติ
    private float totalWeightStomped = 0;
    private int correctCount = 0;
    private int wrongCount = 0;

    void Start()
    {
        summaryPanel.SetActive(false);
        instructionPanel.SetActive(true); // เปิดหน้าอธิบายก่อน
        isGameActive = false;

        // ซ่อนดอกไม้ทั้งหมดตอนเริ่ม
        foreach (var f in flowers) f.SetActive(false);
    }

    public void StartGameAfterInstructions()
    {
        instructionPanel.SetActive(false);
        isGameActive = true;

        currentQuestion = 1;
        correctCount = 0;
        wrongCount = 0;
        timeSpent = 0f;

        GenerateQuestion();
    }

    void Update()
    {
        // จับเวลาเดินหน้า
        if (isGameActive)
        {
            timeSpent += Time.deltaTime;
            int minutes = Mathf.FloorToInt(timeSpent / 60);
            int seconds = Mathf.FloorToInt(timeSpent % 60);
            timerText.text = string.Format("{0:00}:{1:00}", minutes, seconds);

            // =========================================================
            // ระบบรองรับปุ่มเหยียบฮาร์ดแวร์ (หรือเล่นผ่านคีย์บอร์ด)
            // =========================================================

            // ปุ่มที่ 1 (ซ้ายบน) -> กด Q หรือ ลูกศรซ้าย
            if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.LeftArrow))
            {
                OnAnswerPressed(0);
            }

            // ปุ่มที่ 2 (ขวาบน) -> กด W หรือ ลูกศรบน
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            {
                OnAnswerPressed(1);
            }

            // ปุ่มที่ 3 (ซ้ายล่าง) -> กด A หรือ ลูกศรล่าง
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.DownArrow))
            {
                OnAnswerPressed(2);
            }

            // ปุ่มที่ 4 (ขวาล่าง) -> กด S หรือ ลูกศรขวา
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                OnAnswerPressed(3);
            }
        }
    }

    void GenerateQuestion()
    {
        questionCountText.text = $"{currentQuestion}/{totalQuestions}";

        // 1. สุ่มจำนวนดอกไม้ (สมมติว่ามีดอกไม้เตรียมไว้ 9 ดอก ก็สุ่ม 1-9)
        currentAnswer = Random.Range(1, flowers.Length + 1);

        // เปิดแสดงดอกไม้ตามจำนวนที่สุ่มได้
        for (int i = 0; i < flowers.Length; i++)
        {
            flowers[i].SetActive(i < currentAnswer);
        }

        // 2. สร้างตัวเลือก 4 ตัว โดยต้องมีคำตอบที่ถูก 1 อัน และตัวลวง 3 อัน
        List<int> choices = new List<int>();
        choices.Add(currentAnswer);

        while (choices.Count < 4)
        {
            int wrongAns = Random.Range(1, 15); // สุ่มเลขลวง 1 ถึง 14
            if (!choices.Contains(wrongAns)) // ป้องกันเลขซ้ำ
            {
                choices.Add(wrongAns);
            }
        }

        // 3. สลับตำแหน่งตัวเลือก (Shuffle) จะได้ไม่รู้ว่าข้อถูกอยู่ปุ่มไหน
        for (int i = 0; i < choices.Count; i++)
        {
            int temp = choices[i];
            int randomIndex = Random.Range(i, choices.Count);
            choices[i] = choices[randomIndex];
            choices[randomIndex] = temp;
        }

        // 4. นำไปแสดงบนปุ่ม 4 ปุ่ม
        for (int i = 0; i < 4; i++)
        {
            answerTexts[i].text = choices[i].ToString();
            answerTexts[i].gameObject.SetActive(true); // เปิดตัวเลข (เผื่อข้อที่แล้วตอบผิดแล้วมันซ่อนไป)
            choiceButtons[i].color = Color.white;      // คืนค่าสีปุ่มเป็นปกติ
        }
    }

    // =========================================================
    // ส่วนที่เพิ่มและคอมเมนต์สำหรับค่าน้ำหนัก
    // =========================================================

    // ฟังก์ชันใหม่: รองรับค่าน้ำหนักจริงจากฮาร์ดแวร์
    public void OnHardwarePressed(int buttonIndex, float realWeight)
    {
        if (!isGameActive) return;

        // ถ้าปุ่มนี้โดนซ่อนตัวเลขไปแล้ว (ตอบผิดไปแล้ว) ให้กดไม่ได้
        if (!answerTexts[buttonIndex].gameObject.activeSelf) return;

        // 👉 เอาน้ำหนักจริงจากฮาร์ดแวร์มาบวกสะสมที่นี่
        totalWeightStomped += realWeight;

        // ดึงตัวเลขจากปุ่มที่กดมาแปลงเป็น int
        int selectedAnswer = int.Parse(answerTexts[buttonIndex].text);

        if (selectedAnswer == currentAnswer)
        {
            // ตอบถูก
            correctCount++;
            StartCoroutine(HandleCorrectAnswer(buttonIndex));
        }
        else
        {
            // ตอบผิด
            wrongCount++;
            StartCoroutine(HandleWrongAnswer(buttonIndex));
        }
    }

    // ฟังก์ชันเดิม (คอมเมนต์โค้ดสุ่มน้ำหนักเก่าเก็บไว้)
    public void OnAnswerPressed(int buttonIndex)
    {
        /* 
        // --- โค้ดสุ่มน้ำหนักแบบเดิม (เก็บไว้ดูเป็นตัวอย่าง) ---
        if (!isGameActive) return;
        if (!answerTexts[buttonIndex].gameObject.activeSelf) return;

        totalWeightStomped += Random.Range(30f, 60f); // แบบสุ่มเดิม

        int selectedAnswer = int.Parse(answerTexts[buttonIndex].text);

        if (selectedAnswer == currentAnswer)
        {
            correctCount++;
            StartCoroutine(HandleCorrectAnswer(buttonIndex));
        }
        else
        {
            wrongCount++;
            StartCoroutine(HandleWrongAnswer(buttonIndex));
        }
        */

        // สำหรับการกดผ่านเมาส์ในจอ ให้เรียกใช้ฟังก์ชันฮาร์ดแวร์โดยสุ่มน้ำหนักสำรองไปก่อน
        OnHardwarePressed(buttonIndex, Random.Range(30f, 60f));
    }

    // =========================================================

    IEnumerator HandleCorrectAnswer(int index)
    {
        choiceButtons[index].color = Color.green;
        isGameActive = false; // หยุดระบบชั่วคราวไม่ให้กดปุ่มอื่นมั่ว

        yield return new WaitForSeconds(1f); // โชว์สีเขียว 1 วินาที

        if (currentQuestion >= totalQuestions)
        {
            EndGame(); // ครบ 10 ข้อ จบเกม
        }
        else
        {
            currentQuestion++;
            isGameActive = true;
            GenerateQuestion(); // ไปข้อต่อไป
        }
    }

    IEnumerator HandleWrongAnswer(int index)
    {
        choiceButtons[index].color = Color.red;
        yield return new WaitForSeconds(0.5f); // โชว์สีแดงครึ่งวินาที

        choiceButtons[index].color = Color.white;
        answerTexts[index].gameObject.SetActive(false); // ซ่อนตัวเลขที่ตอบผิดไป
    }

    void EndGame()
    {
        isGameActive = false;

        // 1. ซ่อนปุ่มคำตอบและตัวเลขทั้งหมด
        foreach (var btn in choiceButtons)
        {
            if (btn != null) btn.gameObject.SetActive(false);
        }
        foreach (var text in answerTexts)
        {
            if (text != null) text.gameObject.SetActive(false);
        }

        // 2. ซ่อนรูปดอกไม้
        foreach (var f in flowers)
        {
            if (f != null) f.SetActive(false);
        }

        // 3. ซ่อนตัวเลขนับข้อ (มุมซ้ายบน)
        if (questionCountText != null) questionCountText.gameObject.SetActive(false);

        // 4. เปิดหน้าสรุปผล
        summaryPanel.SetActive(true);

        // สรุปผลคะแนน
        summaryText.text = $"Total Exercise: {totalWeightStomped:N0} kg-force\n" +
                           $"Correct: {correctCount} | Wrong: {wrongCount}\n" +
                           $"Time Spent: {Mathf.FloorToInt(timeSpent / 60)} Mins {Mathf.FloorToInt(timeSpent % 60)} Secs";
    }

    public void GoToHome()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }
}