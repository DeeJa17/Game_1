using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

// โครงสร้างข้อมูลสำหรับเก็บรายละเอียดของแต่ละเกม
[System.Serializable]
public class GameInfo
{
    public string gameName;  // ชื่อเกม (เอาไว้ดูง่ายๆ ใน Inspector)
    public string sceneName; // ชื่อ Scene ที่จะโหลด เช่น "MoleGame"
    public Sprite gameIcon;  // รูปไอคอนของเกมที่จะโชว์
}

public class MainMenuController : MonoBehaviour
{
    [Header("UI References")]
    public Image gameIconDisplay; // ลากวัตถุ GameIconDisplay มาใส่ตรงนี้

    [Header("Game List")]
    public GameInfo[] games; // รายชื่อเกมทั้งหมด

    private int currentIndex = 0; // ตัวแปรเก็บว่าตอนนี้เลือกเกมที่เท่าไหร่อยู่

    void Start()
    {
        // อัปเดตรูปภาพทันทีที่เปิดหน้าแรก
        UpdateDisplay();
    }

    // ฟังก์ชันสำหรับปุ่ม "ลูกศรขวา"
    public void NextGame()
    {
        currentIndex++;
        // ถ้าเลื่อนไปจนสุดแล้ว ให้วนกลับมาเกมแรก
        if (currentIndex >= games.Length)
        {
            currentIndex = 0;
        }
        UpdateDisplay();
    }

    // ฟังก์ชันสำหรับปุ่ม "ลูกศรซ้าย"
    public void PreviousGame()
    {
        currentIndex--;
        // ถ้าเลื่อนถอยหลังจนสุด ให้วนไปเกมสุดท้าย
        if (currentIndex < 0)
        {
            currentIndex = games.Length - 1;
        }
        UpdateDisplay();
    }

    // ฟังก์ชันสำหรับเปลี่ยนรูปหน้าจอ
    private void UpdateDisplay()
    {
        if (games.Length > 0 && gameIconDisplay != null)
        {
            gameIconDisplay.sprite = games[currentIndex].gameIcon;
        }
    }

    // ฟังก์ชันสำหรับปุ่ม "จอยเกม" (เล่น)
    public void PlaySelectedGame()
    {
        if (games.Length > 0)
        {
            string sceneToLoad = games[currentIndex].sceneName;
            SceneManager.LoadScene(sceneToLoad);
        }
    }
}