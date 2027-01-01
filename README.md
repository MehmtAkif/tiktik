# Tiktik

A tiny pixel friend that lives on your Windows desktop and keeps your to-do list.

**[Download for Windows](https://github.com/MehmtAkif/tiktik/releases/latest/download/Tiktik.zip)** · free, English and Turkish · [how to install](#install)

![Adding a task with a time, then ticking off three tasks while Tiktik waters a tree into bloom](images/tasks.gif)

Click Tiktik and your list opens. Tick everything off and the list folds back into Tiktik.

## What the list does

- Type a task, press Enter. Buttons under the box set it for today, tomorrow or a later day.
- Add routines with "+ Add a routine": every day, or only on the weekdays you pick. Any task can become a routine from its menu.
- Press Ctrl+Shift+Space in any app to add a task without leaving it. Write the day in the task and it is understood: `tomorrow buy milk`, `gym every monday`. Times work too: `call mom 18:00`. The shortcut is released while a full-screen game or video is open, and can be changed in Settings.
- Give a task or a routine a time with "Add a time", or just type it: `study 18:00`. Tiktik tells you when it is due.
- Add a note after a `#`: `Finish homework #Math`
- Unfinished tasks move on to the next day and show how long they have been waiting.
- Drag tasks between days in the weekly calendar.
- Deleted something by mistake? Undo it.

## What Tiktik does

![Tiktik gets thrown, lands on a folder and floats up with a balloon](images/play.gif)

- Wanders along the taskbar, throws snowballs, naps when you are away.
- Hangs from your mouse and flies when you throw it.
- Rides a balloon up to your desktop icons and sits on them. Drag the folder away and it falls.
- Dances when a music app such as Spotify is playing. It only checks the sound level and records nothing.
- Reads a book on days with a "study" task.
- Reminds you to stretch, and to drink water if "drink water" is on your list.

A new outfit every day, or pick one yourself: right-click Tiktik and open the Wardrobe. There are 13 outfits to start with, eight more to [unlock in the garden](#outfits-from-the-garden), and eight colors:

<img src="images/outfits.gif" width="200" alt="Tiktik in different outfits and colors">

Tiktik is only the first name. The intro asks what you want to call your friend, and you can change it later in Settings.

## Reminders

<img src="images/reminder.png" width="480" alt="Picking a time for a task, and Tiktik ringing a bell when it is due">

When a task is due, Tiktik rings a bell until you answer. Press OK, or "In 10 min" to hear it again. It stays quiet while a full-screen game or video is open and tells you afterwards. If the computer was off, it tells you once when you are back that day. Finish the task early and it does not ring at all.

## Focus together

<img src="images/focus.png" width="640" alt="The focus window before starting, while working, and the page with the week's focus time">

A simple pomodoro timer: right-click Tiktik and open Focus. Click the big time and type any length up to 180 minutes, or pick 25/5, 50/10 or 90/15. Every fourth round ends with a long break. You can pause at any time.

Your focus time for the week is on the button below Start. Click it for a page with a bar for each day; point at a day for its time and rounds, and use the arrows to look back at earlier weeks.

While you work, Tiktik sits at its desk and writes with the time left above its head. On breaks it has tea and plays ball. You can close the window; the timer keeps going.

## The garden

<img src="images/garden.png" width="420" alt="A month in the garden, with trees, flowers and sprouts">

Every day has one plant. Finish a task and it sprouts, finish half and it flowers, finish them all and it becomes a tree. A day without finished tasks is just bare soil; nothing wilts. When the plant grows, Tiktik waters it on your desktop for a few seconds.

Each month is a new garden, and the plants change with the season. Right-click Tiktik and open the Garden to see it, and use the arrows to look back.

### Outfits from the garden

<img src="images/wardrobe.png" width="340" alt="The wardrobe, with two outfits unlocked by the garden and the next ones as shadows">

As your garden grows, Tiktik finds new outfits: a ladybug after 3 plants, then a mushroom hat, a straw hat and more, up to a cherry tree after 90. The wardrobe shows the next ones as shadows. When one opens, Tiktik tries it on and asks if you want to keep it. An outfit you have unlocked stays yours.

## A postcard every Sunday

<img src="images/postcard.png" width="420" alt="A postcard with the week's seven plants, the number of finished tasks and a Tiktik stamp">

On Sunday at 8 pm Tiktik waits with an envelope. Click it to see your week: seven plants, how many tasks you finished, your best day and how long you focused. You can save the card as a picture; it shows only numbers, never the names of your tasks. Missed it? Last week's card stays in the right-click menu.

You do not have to wait for Sunday: the small card button above your list opens "My week", with everything you have done so far.

## Light on your computer

It draws with the processor only, so your graphics card stays free. It uses about 50 MB of memory and pauses while a full-screen app is running.

## Install

You need Windows 10 or 11. There is nothing else to install. It has been tested on Windows 11 only.

1. Download [`Tiktik.zip`](https://github.com/MehmtAkif/tiktik/releases/latest/download/Tiktik.zip) and unzip it.
2. Open `Tiktik.exe`. A short intro shows you around.

Windows may say it does not know the publisher, because the program is not signed. Choose "More info", then "Run anyway". If Smart App Control is on in Windows 11, it may block unsigned programs completely. If you would rather build it yourself, download the source and double-click `derle.bat`; it uses the compiler that comes with Windows.

To start it with Windows, right-click Tiktik, open Settings and turn on "Start when the computer starts".

To remove it, turn that setting off, right-click Tiktik, choose Quit, then delete the folder and `%APPDATA%\Tiktik`.

## Your data

Your list stays on your computer, in `%APPDATA%\Tiktik`. Tiktik has no account and never connects to the internet.

## Languages

English and Turkish. It follows Windows, or you can choose in Settings.

## Code

C# and WPF, no packages. Names and comments in the code are in Turkish. The source is in `kaynak` ("source"), and `Tiktik.exe --veri <folder>` opens a separate list for testing.

Run the tests with Python 3: `py -3 testler/calistir.py`. They run on a separate hidden desktop, so they do not touch your screen, mouse or list, and take about a minute.

## License

[MIT](LICENSE)
