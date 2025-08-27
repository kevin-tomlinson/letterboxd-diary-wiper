# Letterboxd Diary Wiper

A command-line tool to completely wipe all entries from your Letterboxd diary.

## ⚠️ WARNING

**This tool will permanently delete ALL entries from your Letterboxd diary!**

This is irreversible. Make sure you really want to delete everything before running this tool.

## Use Cases

- Cleaning up duplicate entries from a broken sync tool
- Starting fresh with your diary
- Clearing test data

## Prerequisites

- .NET 6.0 or later
- A Letterboxd account

## Installation & Usage

### Option 1: Interactive Mode

1. Clone this repository:
   ```bash
   git clone <repository-url>
   cd diary-wiper
   ```

2. Run the tool:
   ```bash
   dotnet run
   ```

3. Enter your Letterboxd credentials when prompted


### Option 2: Environment Variables (Non-interactive)

1. Set environment variables:
   ```bash
   export LETTERBOXD_USERNAME="your_username"
   export LETTERBOXD_PASSWORD="your_password"
   ```

2. Run the tool:
   ```bash
   dotnet run
   ```

3. The tool will use the environment variables automatically

## Environment Variables

- `LETTERBOXD_USERNAME` - Your Letterboxd username
- `LETTERBOXD_PASSWORD` - Your Letterboxd password

## How It Works

1. **Authentication**: Logs into Letterboxd using your credentials
2. **Discovery**: Scans your diary pages to find all entries
3. **Deletion**: Uses Letterboxd's internal delete API to remove each entry
4. **Progress**: Shows real-time progress as entries are deleted

## Safety Features

- **Progress tracking** - shows how many entries have been deleted
- **Error handling** - continues even if some entries fail to delete
- **Rate limiting** - small delays between requests to be respectful to Letterboxd's servers

## Example Output

```
Letterboxd Diary Wiper
======================

Using username from environment: your_username
Using password from environment variable.


Starting diary wipe...
✓ Authentication successful
Processing diary page 1...
Deleted 50 entries...
Processing diary page 2...
Deleted 127 entries...
✓ Successfully deleted 127 diary entries

Diary wipe complete! You can now use the updated plugin to repopulate.

```

## Troubleshooting

- **Authentication fails**: Check your username and password
- **Some entries fail to delete**: This is normal - the tool will continue with the rest
- **Tool stops unexpectedly**: Run it again - it will pick up where it left off

## After Wiping

After wiping your diary:
1. Your Letterboxd diary will be completely empty
2. You can repopulate it using tools like the [Jellyfin Letterboxd Sync Plugin](https://github.com/danielveigasilva/jellyfin-plugin-letterboxd-sync)
3. All ratings and reviews on individual films will remain intact (only diary entries are deleted)

## Technical Details

- Uses Letterboxd's internal API endpoint: `https://letterboxd.com/s/viewing:{id}/delete`
- Authenticates using cookies and CSRF tokens
- Handles pagination automatically
- Built with .NET 6.0 and HtmlAgilityPack

## License

This tool is provided as-is for educational and personal use. Use at your own risk.

## Disclaimer

This tool is not affiliated with Letterboxd. Always backup your data before using any deletion tools.
