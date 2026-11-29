using System.Collections;
using System.Collections.Generic;

public class FacebookBinding
{
	static FacebookBinding()
	{
		FacebookManager.loginSucceededEvent += delegate
		{
			Facebook.instance.accessToken = getAccessToken();
		};
	}

	public static void init(string applicationId)
	{
		Facebook.instance.accessToken = string.Empty;
	}

	public static bool isSessionValid()
	{
		return false;
	}

	public static string getAccessToken()
	{
		return string.Empty;
	}

	public static void extendAccessToken()
	{
	}

	public static void login()
	{
		loginWithRequestedPermissions(new string[0]);
	}

	public static void loginWithRequestedPermissions(string[] permissions)
	{
		loginWithRequestedPermissions(permissions, null);
	}

	public static void loginWithRequestedPermissions(string[] permissions, string urlSchemeSuffix)
	{
	}

	public static void logout()
	{
	}

	public static void showPostMessageDialog()
	{
		showPostMessageDialogWithOptions(null, null, null, null);
	}

	public static void showPostMessageDialogWithOptions(string link, string linkName, string linkToImage, string caption)
	{
		showDialog("stream.publish", new Dictionary<string, string>());
	}

	public static void showDialog(string dialogType, Dictionary<string, string> options)
	{
	}

	public static void restRequest(string restMethod, string httpMethod, Hashtable keyValueHash)
	{
	}
}
