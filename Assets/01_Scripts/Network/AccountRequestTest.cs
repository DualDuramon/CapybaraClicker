using UnityEngine;

public class AccountRequest
{
    public string email;
    public string password;

    public AccountRequest(string email, string password)
    {
        this.email = email;
        this.password = password;
    }
}

public class AccountRequestTest : MonoBehaviour
{
    private async void Start()
    {
        AccountRequest requestData = new AccountRequest("ddd@dddom.com", "123");
        string data = JsonUtility.ToJson(requestData);

        ServerResponse response = await ServerAPI.PostAsync("/auth/login", data);

        if (response.IsSuccess)
        {
            Debug.Log(response.Body);
        }
        else
        {
            Debug.Log($"{response.StatusCode} : {response.Body}");
        }
    }
}
