// Letterboxd Diary Wiper
// A tool to completely wipe all entries from your Letterboxd diary
// WARNING: This will permanently delete ALL diary entries!

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using HtmlAgilityPack;

namespace LetterboxdDiaryWiper
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("Letterboxd Diary Wiper");
            Console.WriteLine("======================");
            Console.WriteLine();
            
            // Try to get credentials from environment variables first
            var username = Environment.GetEnvironmentVariable("LETTERBOXD_USERNAME");
            var password = Environment.GetEnvironmentVariable("LETTERBOXD_PASSWORD");
            
            // Fall back to interactive input if not set
            if (string.IsNullOrEmpty(username))
            {
                Console.Write("Letterboxd Username: ");
                username = Console.ReadLine();
                
                if (string.IsNullOrEmpty(username))
                {
                    Console.WriteLine("Username cannot be empty.");
                    return;
                }
            }
            else
            {
                Console.WriteLine($"Using username from environment: {username}");
            }
            
            if (string.IsNullOrEmpty(password))
            {
                Console.Write("Letterboxd Password: ");
                password = ReadPassword();
                Console.WriteLine();
            }
            else
            {
                Console.WriteLine("Using password from environment variable.");
            }
            
            Console.WriteLine();
            
            Console.WriteLine();
            Console.WriteLine("Starting diary wipe...");
            
            var api = new LetterboxdApi();
            
            try
            {
                await api.Authenticate(username, password);
                Console.WriteLine("✓ Authentication successful");
                
                var deletedCount = await api.WipeEntireDiary();
                Console.WriteLine($"✓ Successfully deleted {deletedCount} diary entries");
                Console.WriteLine();
                Console.WriteLine("Diary wipe complete! You can now use the updated plugin to repopulate.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Error: {ex.Message}");
            }
            
            Console.WriteLine();
        }
        
        static string ReadPassword()
        {
            var password = new StringBuilder();
            ConsoleKeyInfo key;
            
            do
            {
                key = Console.ReadKey(true);
                if (key.Key != ConsoleKey.Backspace && key.Key != ConsoleKey.Enter)
                {
                    password.Append(key.KeyChar);
                    Console.Write("*");
                }
                else if (key.Key == ConsoleKey.Backspace && password.Length > 0)
                {
                    password.Remove(password.Length - 1, 1);
                    Console.Write("\b \b");
                }
            } while (key.Key != ConsoleKey.Enter);
            
            return password.ToString();
        }
    }
    
    public class LetterboxdApi
    {
        private string cookie = string.Empty;
        private string csrf = string.Empty;
        private string username = string.Empty;

        public async Task Authenticate(string username, string password)
        {
            this.username = username;
            string url = "https://letterboxd.com/user/login.do";

            using (var client = new HttpClient())
            {
                var cookieContainer = new CookieContainer();
                using (var handler = new HttpClientHandler() { CookieContainer = cookieContainer })
                using (var clientWithCookies = new HttpClient(handler))
                {
                    // Get login page to extract CSRF token
                    var loginPageResponse = await clientWithCookies.GetAsync("https://letterboxd.com/sign-in/").ConfigureAwait(false);
                    var loginPageContent = await loginPageResponse.Content.ReadAsStringAsync().ConfigureAwait(false);
                    
                    var doc = new HtmlDocument();
                    doc.LoadHtml(loginPageContent);
                    
                    var csrfInput = doc.DocumentNode.SelectSingleNode("//input[@name='__csrf']");
                    if (csrfInput == null)
                        throw new Exception("Could not find CSRF token");
                    
                    this.csrf = csrfInput.GetAttributeValue("value", string.Empty);
                    
                    // Perform login
                    var content = new FormUrlEncodedContent(new Dictionary<string, string>
                    {
                        { "__csrf", this.csrf },
                        { "username", username },
                        { "password", password },
                        { "remember", "true" }
                    });

                    var response = await clientWithCookies.PostAsync(url, content).ConfigureAwait(false);
                    
                    if (!response.IsSuccessStatusCode)
                        throw new Exception($"Login failed with status: {response.StatusCode}");
                    
                    // Extract cookies
                    this.cookie = CookieToString(cookieContainer.GetCookies(new Uri("https://letterboxd.com")));
                    
                    if (string.IsNullOrEmpty(this.cookie))
                        throw new Exception("Authentication failed - no cookies received");
                }
            }
        }

        public async Task<int> WipeEntireDiary()
        {
            int deletedCount = 0;
            int pageNum = 1;
            bool hasMore = true;
            
            while (hasMore)
            {
                Console.WriteLine($"Processing diary page {pageNum}...");
                
                var entries = await GetDiaryEntries(pageNum);
                
                if (entries.Count == 0)
                {
                    hasMore = false;
                    break;
                }
                
                // Process all entries on the current page
                foreach (var entryId in entries)
                {
                    try
                    {
                        bool deleted = await DeleteDiaryEntry(entryId);
                        if (deleted)
                        {
                            deletedCount++;
                            Console.Write($"\rDeleted {deletedCount} entries...");
                        }
                        else
                        {
                            Console.WriteLine($"\nWarning: Failed to delete entry {entryId}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"\nError deleting entry {entryId}: {ex.Message}");
                    }
                    
                    // Small delay to be nice to the server
                    await Task.Delay(50); // Reduced delay to speed up
                }
                
                
                
                // Safety check to prevent infinite loops
                if (deletedCount > 10000)
                {
                    Console.WriteLine("\nSafety limit reached (10,000 entries). Stopping.");
                    break;
                }
            }
            
            Console.WriteLine(); // New line after progress updates
            return deletedCount;
        }

        private async Task<List<string>> GetDiaryEntries(int page)
        {
            string url = $"https://letterboxd.com/{this.username}/films/diary/page/{page}/";
            
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("Cookie", this.cookie);
                
                var response = await client.GetStringAsync(url).ConfigureAwait(false);
                
                var doc = new HtmlDocument();
                doc.LoadHtml(response);
                
                var entries = new List<string>();
                
                // Look for diary entry delete buttons or links with viewing IDs
                var deleteLinks = doc.DocumentNode.SelectNodes("//tr[@data-viewing-id]");
                
                if (deleteLinks != null)
                {
                    foreach (var link in deleteLinks)
                    {
                        var viewingId = link.GetAttributeValue("data-viewing-id", string.Empty);
                        if (!string.IsNullOrEmpty(viewingId))
                        {
                            entries.Add(viewingId);
                        }
                    }
                }
                
                return entries;
            }
        }

        private async Task<bool> DeleteDiaryEntry(string viewingId)
        {
            string url = $"https://letterboxd.com/s/viewing:{viewingId}/delete";
            
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Add("Cookie", this.cookie);
                
                var content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    { "__csrf", this.csrf }
                });

                var response = await client.PostAsync(url, content).ConfigureAwait(false);
                
                if (response.IsSuccessStatusCode)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
        }



        private string CookieToString(CookieCollection cookies)
        {
            var cookieString = new StringBuilder();
            foreach (Cookie cookie in cookies)
            {
                cookieString.Append(new CultureInfo("en-US"), $"{cookie.Name}={cookie.Value}");
                cookieString.Append("; ");
            }
            return cookieString.ToString();
        }
    }
}
