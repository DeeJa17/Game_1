using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class BoatDodgeManager : MonoBehaviour
{
    [Header("UI: General")]
    public Slider progressBar;
    public TextMeshProUGUI hpText;
    public GameObject summaryPanel;
    public TextMeshProUGUI summaryText;
    public GameObject instructionPanel;

    [Header("UI: Game Elements")]
    public RectTransform playerBoat;
    public RectTransform[] lanePositions;
    public GameObject[] warningIcons;
    public RectTransform[] obstacles;

    [Header("Settings")]
    public float totalDistance = 100f;
    public float obstacleSpeed = 400f;     // ความเร็วท่อนไม้ตอนร่วง
    public float waitBeforeNext = 1.0f;    // เวลาพักหายใจก่อนจะสุ่มเลนต่อไป

    private float currentDistance = 0f;
    private int currentHP = 3;
    private int currentLane = 0;
    private bool isGameActive = false;
    private float totalWeightStomped = 0;

    void Start()
    {
        // ปิด Raycast เพื่อไม่ให้รูปภาพไปบังปุ่ม
        if (playerBoat != null && playerBoat.GetComponent<Image>() != null) playerBoat.GetComponent<Image>().raycastTarget = false;
        foreach (var w in warningIcons) if (w != null && w.GetComponent<Image>() != null) w.GetComponent<Image>().raycastTarget = false;
        foreach (var o in obstacles) if (o != null && o.GetComponent<Image>() != null) o.GetComponent<Image>().raycastTarget = false;

        summaryPanel.SetActive(false);
        isGameActive = false;

        foreach (var w in warningIcons) w.SetActive(false);
        foreach (var o in obstacles) o.gameObject.SetActive(false);

        if (instructionPanel != null)
        {
            instructionPanel.SetActive(true);
        }
    }

    public void StartGameAfterInstructions()
    {
        if (instructionPanel != null) instructionPanel.SetActive(false);

        currentDistance = 0f;
        currentHP = 3;
        UpdateHPText();

        if (progressBar != null)
        {
            progressBar.minValue = 0;
            progressBar.maxValue = totalDistance;
            progressBar.value = 0;
        }

        if (lanePositions.Length > 0) MoveBoatToLane(0);

        isGameActive = true;

        StopAllCoroutines(); // เคลียร์ระบบเก่าทิ้งก่อนเริ่มใหม่
        StartCoroutine(ObstacleSpawner());
    }

    void Update()
    {
        if (isGameActive)
        {
            currentDistance += Time.deltaTime * 2f;
            if (progressBar != null) progressBar.value = currentDistance;

            if (currentDistance >= totalDistance)
            {
                EndGame(true);
            }

            // =========================================================
            // ระบบรองรับปุ่มเหยียบฮาร์ดแวร์ (หรือเล่นผ่านคีย์บอร์ด)
            // =========================================================

            // เลนที่ 0 (ซ้ายสุด) -> กด Q หรือ ลูกศรซ้าย
            if (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.LeftArrow))
            {
                OnLaneStomped(0);
            }

            // เลนที่ 1 -> กด W หรือ ลูกศรบน
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
            {
                OnLaneStomped(1);
            }

            // เลนที่ 2 -> กด A หรือ ลูกศรล่าง
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.DownArrow))
            {
                OnLaneStomped(2);
            }

            // เลนที่ 3 (ขวาสุด) -> กด S หรือ ลูกศรขวา
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.RightArrow))
            {
                OnLaneStomped(3);
            }
        }
    }

    // =========================================================
    // ส่วนที่เพิ่มและคอมเมนต์สำหรับค่าน้ำหนัก
    // =========================================================

    // ฟังก์ชันใหม่: รองรับค่าน้ำหนักจริงจากฮาร์ดแวร์
    public void OnHardwareLane(int laneIndex, float realWeight)
    {
        if (!isGameActive) return;

        // 👉 เอาน้ำหนักจริงจากฮาร์ดแวร์มาบวกสะสมที่นี่
        totalWeightStomped += realWeight;
        MoveBoatToLane(laneIndex);
    }

    // ฟังก์ชันเดิม (คอมเมนต์โค้ดสุ่มน้ำหนักเก่าเก็บไว้)
    public void OnLaneStomped(int laneIndex)
    {
        /* 
        // --- โค้ดสุ่มน้ำหนักแบบเดิม (เก็บไว้ดูเป็นตัวอย่าง) ---
        if (!isGameActive) return;

        totalWeightStomped += Random.Range(30f, 60f); // แบบสุ่มเดิม
        MoveBoatToLane(laneIndex);
        */

        // สำหรับการกดผ่านคีย์บอร์ด/เมาส์ ให้เรียกใช้ฟังก์ชันฮาร์ดแวร์โดยสุ่มน้ำหนักสำรองไปก่อน
        OnHardwareLane(laneIndex, Random.Range(30f, 60f));
    }

    // =========================================================

    void MoveBoatToLane(int laneIndex)
    {
        currentLane = laneIndex;
        playerBoat.position = lanePositions[laneIndex].position;
    }

    IEnumerator ObstacleSpawner()
    {
        // เริ่มเกมมา รอ 1 วินาทีก่อนเริ่มสุ่ม
        yield return new WaitForSeconds(1f);

        while (isGameActive)
        {
            int randomLane = Random.Range(0, lanePositions.Length);

            // ตรงนี้สำคัญมาก! (ใส่ yield return เพื่อบังคับให้ "รอ" จนกว่าท่อนไม้อันนี้จะตกลงมาเสร็จ ห้ามทำอย่างอื่นซ้อน)
            yield return StartCoroutine(SpawnSequence(randomLane));

            // เมื่อท่อนไม้หายไปแล้ว ให้พักหายใจตามที่ตั้งเวลาไว้ ค่อยเริ่มอันต่อไป
            yield return new WaitForSeconds(waitBeforeNext);
        }
    }

    IEnumerator SpawnSequence(int lane)
    {
        // 1. แจ้งเตือนกระพริบ 5 วินาที (วน 5 รอบ รอบละ 1 วินาที)
        for (int i = 0; i < 5; i++)
        {
            if (!isGameActive) yield break;
            warningIcons[lane].SetActive(true);
            warningIcons[lane].transform.position = lanePositions[lane].position;
            yield return new WaitForSeconds(0.5f);

            warningIcons[lane].SetActive(false);
            yield return new WaitForSeconds(0.5f);
        }

        if (!isGameActive) yield break;
        warningIcons[lane].SetActive(false); // ปิดแจ้งเตือนให้ชัวร์

        // 2. ปล่อยอุปสรรคลงมา
        RectTransform obs = obstacles[lane];
        obs.gameObject.SetActive(true);

        Vector3 targetPos = lanePositions[lane].position;
        Vector3 startPos = targetPos;
        startPos.y += 800f; // เริ่มร่วงจากด้านบน
        obs.position = startPos;

        // เลื่อนลงมาเรื่อยๆ
        while (isGameActive)
        {
            obs.position -= new Vector3(0, obstacleSpeed * Time.deltaTime, 0);

            // เช็กว่าอุปสรรคลงมาถึงระดับแกน Y ของปุ่ม (จุดชน) หรือยัง
            if (obs.position.y <= targetPos.y)
            {
                // ถ้าถึงจุดชน และเรืออยู่เลนเดียวกัน = โดนดาเมจ
                if (currentLane == lane)
                {
                    TakeDamage();
                }

                // เบรกลูปออกทันที ไม่ให้ทะลุปุ่ม
                break;
            }

            yield return null;
        }

        // 3. ซ่อนอุปสรรคทันที
        obs.gameObject.SetActive(false);
    }

    void TakeDamage()
    {
        currentHP--;
        UpdateHPText();
        StartCoroutine(FlashBoat());

        if (currentHP <= 0)
        {
            EndGame(false);
        }
    }

    IEnumerator FlashBoat()
    {
        Image boatImg = playerBoat.GetComponent<Image>();
        boatImg.color = Color.red;
        yield return new WaitForSeconds(0.2f);
        boatImg.color = Color.white;
    }

    void UpdateHPText()
    {
        if (hpText != null) hpText.text = $"HP {currentHP}/3";
    }

    void EndGame(bool isWin)
    {
        isGameActive = false;
        StopAllCoroutines();

        // ซ่อนเรือและอุปสรรคเมื่อจบเกม (ป้องกันการซ้อนทับแบบเกมบวกเลข)
        if (playerBoat != null) playerBoat.gameObject.SetActive(false);
        foreach (var o in obstacles) if (o != null) o.gameObject.SetActive(false);
        foreach (var w in warningIcons) if (w != null) w.SetActive(false);

        summaryPanel.SetActive(true);

        string resultMsg = isWin ? "Winner!" : "Game Over";

        summaryText.text = $"{resultMsg}\n" +
                           $"Total Exercise: {totalWeightStomped:N0} kg-force";
    }

    public void GoToHome()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }
}