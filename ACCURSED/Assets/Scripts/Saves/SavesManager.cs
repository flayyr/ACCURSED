using Esper.ESave;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1)]
public class SavesManager : MonoBehaviour
{
    public static SavesManager Instance;

    //private SaveFileSetup saveFileSetup;
    private SaveFile saveFile;

    [SerializeField] string gameStartScene;
    [SerializeField] Vector3 gameStartPosition;
    [SerializeField] string[] ignoredSceneNames;

    string savedScene;
    float playerPosX;
    float playerPosY;

    private void Awake() {
        DontDestroyOnLoad(gameObject);

        if (Instance != null) {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        //saveFileSetup = GetComponent<SaveFileSetup>();
        //saveFile = saveFileSetup.GetSaveFile();
        SaveFileSetupData saveFileSetupData = new SaveFileSetupData() {
            fileName = "Default Empty Save File",
            saveLocation = SaveFileSetupData.SaveLocation.PersistentDataPath,
            filePath = "Saves",
            encryptionMethod = SaveFileSetupData.EncryptionMethod.None,
            addToStorage = false
        };
        saveFile = new SaveFile(saveFileSetupData);
    }

#if UNITY_EDITOR
    private void Update() {
        if (Input.GetKeyDown(KeyCode.Backslash)) {
            saveFile.DeleteFile();
            SaveStorage.instance.DeleteAllSaves();
            Debug.Log("deleted all saves");
        }
    }
#endif

    public void AddData<T>(string reference, T data) {
        saveFile.AddOrUpdateData(reference, data);
    }

    public bool TryLoadData<T>(string reference, out T output) {
        if (saveFile.HasData(reference)) {
            output = saveFile.GetData<T>(reference);
            return true;
        }
        output = default(T);
        return false;
    }

    public void Save() {
        if(!ignoredSceneNames.Contains(SceneManager.GetActiveScene().name))
            saveFile.AddOrUpdateData("_SceneName", SceneManager.GetActiveScene().name);
        saveFile.AddOrUpdateData("_playerPosX", PersistentPlayer.Instance.transform.position.x);
        saveFile.AddOrUpdateData("_playerPosY", PersistentPlayer.Instance.transform.position.y);
        saveFile.Save();
    }

    public void OpenSave(string saveName) {
        if (!SaveStorage.instance.ContainsKey(saveName)) {
            Debug.LogError("A save with the name " + saveName + " does not exist!!");
            return;
        }

        saveFile = SaveStorage.instance.GetSaveByFileName(saveName);
        LoadSave();
    }

    public void CreateNewSave(string saveName) {
        SaveFileSetupData saveFileSetupData = new SaveFileSetupData() {
            fileName = saveName,
            saveLocation = SaveFileSetupData.SaveLocation.PersistentDataPath,
            filePath = "Saves",
            encryptionMethod = SaveFileSetupData.EncryptionMethod.None,
            addToStorage = true
        };
        saveFile = new SaveFile(saveFileSetupData);
        SaveStorage.instance.AddSave(saveFile);

        Debug.Log("ADDED NEW SAVE TO SAVE STORAGE "+saveName);

        saveFile.AddOrUpdateData("_SceneName", gameStartScene);
        saveFile.AddOrUpdateData("_playerPosX", gameStartPosition.x);
        saveFile.AddOrUpdateData("_playerPosY", gameStartPosition.y);
        LoadSave();
    }

    public void DeleteSave(string saveName) {
        if (!SaveStorage.instance.saves.TryGetValue(saveName, out SaveFile toDelete) || toDelete == null)
        {
            Debug.LogWarning("Save file '" + saveName + "' is missing from save storage; its slot reference may be stale.");
            return;
        }
        SaveStorage.instance.RemoveSave(toDelete);
        toDelete.DeleteFile();
    }

    private void LoadSave() {
        if(!TryLoadData("_SceneName", out savedScene)) {
            Debug.LogError("no scenes saved");
        }
        if (!TryLoadData("_playerPosX", out playerPosX)) {
            Debug.LogError("no x position saved");
        }
        if (!TryLoadData("_playerPosY", out playerPosY)) {
            Debug.LogError("no y position saved");
        }
        RoomTransitionManager.Instance.BeginTransition(savedScene, SetPlayerPos);
    }

    private void SetPlayerPos() {
        PersistentPlayer.Instance.transform.position = new Vector3(playerPosX, playerPosY, 0);
    }
}
