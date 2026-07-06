using System.Collections.Generic;

namespace FSLearnUI
{
    public class UserPreferences
    {
        public string language { get; set; }
        public string theme { get; set; }
        public bool notification { get; set; }

        public UserPreferences()
        {
            language = "Filipino";
            theme = "dark";
            notification = true;
        }
    }

    public class UserData
    {
        public int id { get; set; }
        public string username { get; set; }
        public string password { get; set; }
        public string email { get; set; }
        public string role { get; set; }
        public string created_at { get; set; }
        public string last_login { get; set; }
        public UserPreferences preferences { get; set; }

        public UserData()
        {
            role = "Teacher";
            preferences = new UserPreferences();
        }
    }

    public class GestureMetadata
    {
        public string prediction { get; set; }
        public double confidence { get; set; }
        public string mode { get; set; }
        public string sentence { get; set; }
        public int fps { get; set; }
        public string error { get; set; }
    }
}
