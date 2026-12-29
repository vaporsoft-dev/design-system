// The controls for Avalonia, WPF and WinUI 3: the one place that says what
// each is called, what it is for and which properties it has. From it come
// the property code with its XML docs (kit-code.mjs) and the index agents read
// (scripts/agent-index.mjs), so the two can't differ.
//
//   web      the component in components/ with the same look
//   use/not  when to pick the control, and what to pick instead
//   props    name: [type, default, what it does]. "binding" is a path into an
//            item of ItemsSource, "brush" a colour, an [array] the allowed values,
//            "slot" a control that stands in a place of its own.
//            After the text: "TwoWay" for a value the control changes, and the
//            method in the .cs file that keeps a value within its limits.
//   content  what goes between the tags
//   events   name: what happened

import { DRAWN, DRAWN_ENUMS } from './kit-drawn.mjs';

const LOOKS = ['System', 'Lines', 'Bench', 'Tray', 'Chamber', 'Rack', 'Section', 'Slide'];
const KEYS = ['Auto', 'All', 'Close', 'None'];

export const CONTROLS = {
  // ---------- whole screens ----------
  AppWindow: {
    base: 'Window', web: 'AppWindow',
    summary: 'The window of an app: title bar, side panel, page and status bar, in one of seven looks.',
    use: 'As the main window of every app. It gives each part in Tools its place, and shows toasts.',
    not: 'For a dialog; use Dialog.',
    content: 'The page: an AppPage, or a ContentControl bound to the current one.',
    props: {
      Mark: ['string', null, 'The kanji of the app, for the heading of Section.'],
      Subtitle: ['string', null, 'Small text after the title, such as the document or the version.'],
      Look: [LOOKS, 'System', 'Which of the seven windows it is. System follows the computer: Tray on Windows, Chamber on macOS and Bench on Linux.'],
      Note: ['string', null, 'A sentence under the subtitle, in the windows that show the heading of the page: Chamber and Section.'],
      Keys: [KEYS, 'Auto', 'The window keys. Auto is what the window has by itself: close alone in Bench, and all three in the others. None is for a tiling desktop.'],
      IsLauncherWide: ['bool', false, 'Shows the names beside the icons in the launcher of Rack.'],
      Menu: ['slot', null, 'A menu bar in the title bar.'],
      Tools: ['controls', null, 'The parts of the window. Each, such as AppMenu, ViewSwitcher or AlertKey, goes to the place that the window has for it. Other controls stand before the window keys.'],
      ShowPin: ['bool', false, 'Shows the key that keeps the window on top.'],
      ShowFullScreen: ['bool', false, 'Shows the key for full screen. F11 does the same.'],
      ShowCollapse: ['bool', false, 'Shows the key that rolls the window up to its title bar.'],
      ShowSnap: ['bool', false, 'Shows the key with places on the screen for the window.'],
      ShowPanelKey: ['bool', false, 'Shows the key that folds the side panel away.'],
      IsSidebarOpen: ['bool', true, 'Whether the sidebar shows.', 'TwoWay'],
      Sidebar: ['slot', null, 'What stands in the side panel, usually a Sidebar. For two to six pages a ViewSwitcher in Tools does the same.'],
      SidebarWidth: ['double', 240, 'The width of the side panel with that Sidebar.'],
      StatusBar: ['slot', null, 'What stands below the page, usually a StatusBar.'],
    },
    example: `<vs:AppWindow xmlns="https://github.com/avaloniaui" xmlns:vs="urn:vaporsoft"
              Title="Sample" Mark="彰" Subtitle="Overview" Width="1200" Height="800">
  <vs:AppWindow.Tools>
    <vs:ViewSwitcher>
      <vs:ChromeKey Icon="home" Text="Overview"/>
      <vs:ChromeKey Icon="settings" Text="Settings"/>
    </vs:ViewSwitcher>
    <vs:HistoryKeys CanGoBack="True"/>
    <vs:CommandField Text="Find anything"/>
    <vs:AlertKey Count="3"/>
  </vs:AppWindow.Tools>
  <vs:AppPage Title="Overview"/>
</vs:AppWindow>`,
  },
  // ---------- the title bar and what you add to it (behaviour in shared/VsTitleBar.cs and shared/ChromeParts.cs) ----------
  VsTitleBar: {
    base: 'Panel', web: 'WindowChrome',
    summary: 'The title bar of a window, in one of seven looks.',
    use: 'In a window that is not an AppWindow.',
    not: 'In an AppWindow, which has one and the same properties.',
    props: {
      Look: [LOOKS, 'System', 'Which of the seven windows it belongs to.'],
      Title: ['string', null, 'The name of the app or of the document.'],
      Subtitle: ['string', null, 'The document or the page. A PathBar takes its place.'],
      Note: ['string', null, 'A sentence under the subtitle, for the heading of Chamber and Section.'],
      Mark: ['string', '仮', 'The kanji of the app, for the heading of Section. Empty shows none.'],
      Menu: ['slot', null, 'A menu bar.'],
      Center: ['slot', null, 'A field of your own in the middle of the free space.'],
      Tools: ['controls', null, 'The parts of the bar, and controls of your own before the window keys.'],
      ShowMinimise: ['bool', true, 'Shows the minimise key.'],
      ShowMaximise: ['bool', true, 'Shows the maximise key.'],
      ShowClose: ['bool', true, 'Shows the close key.'],
      Keys: [KEYS, 'Auto', 'Which of these three the window has. Auto is its own choice: close alone in Bench, and all three in the others.'],
      ShowPin: ['bool', false, 'Shows the key that keeps the window on top.'],
      ShowFullScreen: ['bool', false, 'Shows the key for full screen.'],
      ShowCollapse: ['bool', false, 'Shows the key that rolls the window up.'],
      ShowSnap: ['bool', false, 'Shows the key with places on the screen for the window.'],
      ShowPanelKey: ['bool', false, 'Shows the key that folds the side panel away.'],
      IsActive: ['bool', true, 'Whether the window is in use.'],
      IsMaximised: ['bool', false, 'Whether the window is maximised.'],
      IsFullScreen: ['bool', false, 'Whether the window fills the screen.'],
      IsPinned: ['bool', false, 'Whether the window stays on top.'],
      IsCollapsed: ['bool', false, 'Whether the window is rolled up to this bar.'],
      SidebarWidth: ['double', 0, 'The width of the side panel when the app fills it itself, or 0 for the one that the window has.'],
      IsSidebarOpen: ['bool', true, 'Whether the side panel shows.', 'TwoWay'],
      IsLauncherWide: ['bool', false, 'Shows the names beside the icons in the launcher of Rack.'],
    },
    events: { ActionRequested: 'A window key, or a place on the screen, was chosen.' },
    example: `<vs:VsTitleBar Look="Tray" Title="Sample" Mark="彰" ShowPin="True">
  <vs:VsTitleBar.Tools>
    <vs:LockSwitch/>
    <vs:AlertKey Count="3"/>
  </vs:VsTitleBar.Tools>
</vs:VsTitleBar>`,
  },
  ChromeKey: {
    base: 'Button', web: 'ChromeParts',
    summary: 'A key in the title bar, with an icon, a text or both.',
    use: 'In AppWindow.Tools, for an action that every page has.',
    not: 'On a page; use Button.',
    props: {
      Icon: ['string', null, 'The name of an icon.'],
      Text: ['string', null, 'The text. A key with only an icon is square; give it a tooltip.'],
      Hint: ['string', null, 'The shortcut, such as Ctrl K.'],
      Count: ['int', 0, 'A number: beside a text, in the corner of a square key. 0 shows none.'],
      IsOn: ['bool', false, 'Whether what it switches is on.'],
      Open: ['int', 0, 'How many windows of this place are open, up to 3: the marks on its edge in the launcher of Rack.'],
      Menu: ['flyout', null, 'A menu that it opens. On a page or a document it opens by the other mouse button.'],
    },
    example: '<vs:ChromeKey Icon="settings" Text="Settings"/>',
  },
  AppMenu: {
    base: 'ChromeKey', web: 'ChromeParts',
    summary: 'The name of the app with an arrow, because it opens a menu.',
    use: 'In AppWindow.Tools, for what belongs to the whole app: settings, updates, about. It takes the place of the title.',
    not: 'For a menu bar with File and Edit; use AppWindow.Menu.',
    props: {},
    example: '<vs:AppMenu><vs:AppMenu.Menu><MenuFlyout><MenuItem Header="Settings"/><MenuItem Header="About Sample"/></MenuFlyout></vs:AppMenu.Menu></vs:AppMenu>',
  },
  CommandField: {
    base: 'ChromeKey', web: 'ChromeParts',
    summary: 'A field in the title bar that opens the command palette or a search.',
    use: 'In AppWindow.Tools, when an app has a search or many commands. Where there is no room for a field it is a key. Give it a Palette, or handle Click for a search of your own.',
    not: 'To type in; use SearchField on the page.',
    props: { Palette: ['CommandPalette', null, 'The commands that it opens. The shortcut in Hint opens them too, from anywhere in the window.'] },
    example: '<vs:CommandField Text="Search or run a command" Hint="Ctrl K"/>',
  },
  LockSwitch: {
    base: 'ChromeKey', web: 'ChromeParts',
    summary: 'Shows whether the document can be edited, and is the switch for it.',
    use: 'In AppWindow.Tools, for a document that opens read-only.',
    not: 'For a setting; use ToggleSwitch.',
    props: { IsEditing: ['bool', false, 'Whether the document can be edited.', 'TwoWay'] },
    example: '<vs:LockSwitch/>',
  },
  WindowList: {
    base: 'ChromeKey', web: 'ChromeParts',
    summary: 'Counts the other windows of the app and brings one forward. It fills itself, and hides while there are none.',
    use: 'In AppWindow.Tools, when an app can have more windows.',
    not: 'For documents in one window; use ChromeTabs.',
    props: {},
    example: '<vs:WindowList/>',
  },
  AlertKey: {
    base: 'ChromeKey', web: 'ChromeParts',
    summary: 'A bell with the number of new messages in Count.',
    use: 'In AppWindow.Tools, to open the notifications.',
    not: 'For the messages themselves; use NotificationList.',
    props: {},
    example: '<vs:AlertKey Count="3"/>',
  },
  AccountKey: {
    base: 'ChromeKey', web: 'ChromeParts',
    summary: 'Who is signed in, as a square tile with two letters.',
    use: 'In AppWindow.Tools, with a Menu for the account.',
    not: 'For a person in a list; use a Seal or a picture.',
    props: { Initials: ['string', null, 'One or two letters.'] },
    example: '<vs:AccountKey Initials="CA"/>',
  },
  LoomProgress: {
    base: 'Panel', web: 'ChromeParts',
    summary: 'Work in the background: nine squares that fill one after the other, or a bar with its name where there is room.',
    use: 'In AppWindow.Tools, for work that goes on while you change pages.',
    not: 'On a page; use Meter with the look Loom.',
    props: {
      Value: ['double', 0, 'How much is done, from 0 to 100.'],
      Title: ['string', null, 'What is going on, such as Exporting.'],
      Text: ['string', null, 'How far it is. Without one it is the percentage.'],
    },
    example: '<vs:LoomProgress Title="Exporting" Value="62"/>',
  },
  DocumentId: {
    base: 'Panel', web: 'ChromeParts',
    summary: 'The number of the app or of a document, in mono.',
    use: 'In AppWindow.Tools, when documents have a number.',
    not: 'For the version of the app; use the status bar.',
    props: { Text: ['string', null, 'The number, such as VS-AK-01.'] },
    example: '<vs:DocumentId Text="VS-AK-01"/>',
  },
  HistoryKeys: {
    base: 'Panel', web: 'ChromeParts',
    summary: 'Back and forward through where you have been.',
    use: 'In AppWindow.Tools, when pages open from each other.',
    not: 'For undo and redo; use a Toolbar.',
    props: {
      CanGoBack: ['bool', false, 'Whether there is a page to go back to.'],
      CanGoForward: ['bool', false, 'Whether there is a page to go forward to.'],
    },
    events: { Back: 'Back was pressed.', Forward: 'Forward was pressed.' },
    example: '<vs:HistoryKeys CanGoBack="True"/>',
  },
  ChromeGroup: {
    base: 'Panel', web: 'ChromeParts',
    summary: 'Keys that belong together. PathBar, ViewSwitcher and ChromeTabs are made of it.',
    use: 'Through one of those.',
    not: 'By itself.',
    content: 'ChromeKeys, or set ItemsSource.',
    props: {
      ItemsSource: ['list', null, 'What the keys are for. The text of a key is the text of its item.'],
      SelectedIndex: ['int', 0, 'The number of the selected key, from 0.', 'TwoWay'],
    },
    events: { Selected: 'A key was chosen. SelectedIndex has its number.' },
    example: '<vs:ChromeGroup><vs:ChromeKey Text="One"/><vs:ChromeKey Text="Two"/></vs:ChromeGroup>',
  },
  PathBar: {
    base: 'ChromeGroup', web: 'ChromeParts',
    summary: 'Where you are, as steps that you can press. The last one is the page you are on.',
    use: 'In AppWindow.Tools, when pages or folders lie inside each other.',
    not: 'For the main pages; use Sidebar or ViewSwitcher.',
    content: 'ChromeKeys with a Text, or set ItemsSource.',
    props: {},
    example: '<vs:PathBar><vs:ChromeKey Text="Library"/><vs:ChromeKey Text="Kitchen"/></vs:PathBar>',
  },
  ViewSwitcher: {
    base: 'ChromeGroup', web: 'ChromeParts',
    summary: 'The two to six main pages of an app. Each window shows them its own way: in the bar, down the side, in a launcher or as a pager.',
    use: 'In AppWindow.Tools, for the main navigation.',
    not: 'For more than six pages, or pages in groups; use Sidebar.',
    content: 'ChromeKeys with an Icon and a Text. A Count shows how much is in a page.',
    props: {},
    example: '<vs:ViewSwitcher SelectedIndex="0"><vs:ChromeKey Icon="grid" Text="Library" Count="128"/><vs:ChromeKey Icon="layers" Text="Recipes"/></vs:ViewSwitcher>',
  },
  ChromeTabs: {
    base: 'ChromeGroup', web: 'ChromeParts',
    summary: 'The open documents, as tabs or as a list, with a key for a new one.',
    use: 'In AppWindow.Tools, when one window holds several documents.',
    not: 'For views of one thing on a page; use TabControl.',
    content: 'ChromeKeys with a Text and an Icon, or set ItemsSource.',
    props: {
      ShowAdd: ['bool', false, 'Shows the key for a new document.'],
      ShowClose: ['bool', false, 'Shows a cross in each tab. Handle Closed, and take the document away yourself.'],
    },
    events: { Added: 'The key for a new document was pressed.', Closed: 'The cross of a document was pressed. The number says which one, from 0.' },
    example: '<vs:ChromeTabs ShowAdd="True" ShowClose="True"><vs:ChromeKey Icon="file/png" Text="Chest"/><vs:ChromeKey Icon="file/png" Text="Lantern"/></vs:ChromeTabs>',
  },
  AppPage: {
    base: 'ItemsControl', web: 'AppPage',
    summary: 'A page of an app: its head, then its sections below each other, with the right spaces.',
    use: 'As the root of every screen. It scrolls by itself.',
    not: 'Inside another AppPage; use Section.',
    content: 'Sections, tables, charts or any controls, one below the other.',
    props: {
      Title: ['string', null, 'The title of the page.'],
      Kanji: ['string', null, 'One or two kanji for the seal beside the title.'],
      Number: ['string', null, 'The number of the page in the app, such as 02.'],
      Path: ['string', null, 'Where the page is, such as Akira / Settings. Shown in capitals.'],
      DocumentId: ['string', null, 'The document id at the far end of the first line.'],
      Actions: ['controls', null, 'Buttons or a search field at the end of the title line, beside each other.'],
      Fill: ['bool', false, 'Gives the last child all the height that is left and stops the page from scrolling. For a Table or a list that scrolls itself.'],
    },
    example: `<vs:AppPage Kanji="設" Number="02" Path="Sample / Settings" Title="Settings">
  <vs:Section Number="01" Title="General">
    <vs:SettingsRow Title="Start with the computer"><ToggleSwitch/></vs:SettingsRow>
  </vs:Section>
</vs:AppPage>`,
  },
  PageHeader: {
    base: 'ItemsControl', web: 'SectionHead',
    summary: 'The head of a page: seal, number, path, document id, title and actions.',
    use: 'Only when a screen is not an AppPage.',
    not: 'Inside an AppPage, which has the same properties.',
    content: 'The actions at the end of the title line, beside each other.',
    props: {
      Title: ['string', null, 'The title.'],
      Kanji: ['string', null, 'One or two kanji for the seal.'],
      Number: ['string', null, 'The number, such as 02.'],
      Path: ['string', null, 'Where the page is. Shown in capitals.'],
      DocumentId: ['string', null, 'The document id at the far end.'],
    },
    example: `<vs:PageHeader Kanji="動" Number="03" Path="Sample / Processes" Title="Processes">
  <Button Content="Refresh"/>
</vs:PageHeader>`,
  },
  Section: {
    base: 'ItemsControl', web: 'SectionHead',
    summary: 'A captioned box of rows: a group of settings, details or anything else.',
    use: 'To group what belongs together on an AppPage. Draws the box and the lines between the rows.',
    not: 'Around a Table, or another Section.',
    content: 'The rows, one below the other: SettingsRow, Detail, or any control.',
    props: {
      Number: ['string', null, 'The number of the section on its page, such as 01.'],
      Title: ['string', null, 'What the section shows. Shown in capitals.'],
      Actions: ['controls', null, 'What stands at the end of the caption: a TextBlock with a count, or small buttons.'],
      Note: ['string', null, 'A sentence below the box.'],
      Boxed: ['bool', true, 'Draws the box and the lines. Turn it off for content with a border of its own.'],
    },
    example: `<vs:Section Number="01" Title="Privacy" Note="Nothing leaves this computer.">
  <vs:SettingsRow Title="Hide command lines" Help="They can hold passwords."><ToggleSwitch IsChecked="True"/></vs:SettingsRow>
</vs:Section>`,
  },
  Caption: {
    base: 'ItemsControl', web: 'SectionHead',
    summary: 'A small numbered caption with a line under it.',
    use: 'Above a Table, a chart or a card that is not in a Section.',
    not: 'Above a Section, which has a caption of its own.',
    content: 'What stands at the far end: a TextBlock with a count, or small buttons.',
    props: {
      Number: ['string', null, 'The number, such as 01.'],
      Title: ['string', null, 'What is below. Shown in capitals.'],
    },
    example: `<vs:Caption Number="01" Title="Running"/>`,
  },

  // ---------- settings and details ----------
  SettingsRow: {
    base: 'ItemsControl', web: 'SettingsRow',
    summary: 'One setting: title and help on the left, its control on the right.',
    use: 'For every setting, inside a Section.',
    not: 'For a value nobody can change; use Detail.',
    content: 'The control: a ToggleSwitch, ComboBox, Segments, TextBox or Button. It takes its accessible name from the title. More controls stand beside it, such as a Button or a TextBlock with the unit.',
    props: {
      Title: ['string', null, 'What the setting does.'],
      Help: ['string', null, 'One sentence below the title.'],
      Icon: ['string', null, 'The name of an icon before the title.'],
      Details: ['controls', null, 'More rows, shown below when the row is open. The row gets a chevron.'],
      IsExpanded: ['bool', false, 'Whether the details are open.', 'TwoWay'],
    },
    example: `<vs:SettingsRow Title="Folder" Help="New files are saved here.">
  <TextBox Text="{Binding Folder}" Width="240"/>
  <Button Content="Choose" Command="{Binding ChooseFolder}"/>
</vs:SettingsRow>`,
  },
  Detail: {
    base: 'ContentControl', web: 'DetailList',
    summary: 'One name and its value. Text that does not fit is trimmed and shown in full in a tooltip.',
    use: 'For facts, in a Section or a DetailList.',
    not: 'For something that can be changed; use SettingsRow.',
    content: 'Something else than text as the value, such as a Status.',
    props: {
      Title: ['string', null, 'The name of the value.'],
      Value: ['object', null, 'The value.'],
      Format: ['string', null, 'How the value is written, such as {}{0:N0} MB.'],
      Note: ['string', null, 'An explanation, shown by an info icon after the value.'],
      Group: ['string', null, 'The heading the row stands under. Set by DetailList.'],
    },
    example: `<vs:Detail Title="Processor" Value="8 cores"/>`,
  },
  DetailList: {
    base: 'ItemsControl', web: 'DetailList',
    summary: 'Names and values from a list, with group headings.',
    use: 'When the rows come from data. Bind ItemsSource and name the parts of an item.',
    not: 'For more than one value per row; use Table.',
    content: 'Detail elements, when the rows are fixed.',
    props: {
      TitleBinding: ['binding', null, 'The name of the value.'],
      ValueBinding: ['binding', null, 'The value.'],
      NoteBinding: ['binding', null, 'The explanation behind the info icon.'],
      GroupBinding: ['binding', null, 'The group. A heading appears where it changes.'],
    },
    example: `<vs:DetailList ItemsSource="{Binding Details}" TitleBinding="{Binding Name}" ValueBinding="{Binding Value}"/>`,
  },

  // ---------- lists and choices ----------
  Sidebar: {
    base: 'ListBox', web: 'Sidebar',
    summary: 'The pages of an app: icon, name, a count or summary, and group headings. One is selected.',
    use: 'For the main navigation, in AppWindow.Sidebar.',
    not: 'For two to five views of the same thing; use a TabControl.',
    content: 'SidebarItem elements, when the pages are fixed.',
    props: {
      IconBinding: ['binding', null, 'The name of the icon.'],
      TitleBinding: ['binding', null, 'The name.'],
      DetailBinding: ['binding', null, 'A count or short summary at the end.'],
      GroupBinding: ['binding', null, 'The group. A heading appears where it changes.'],
    },
    example: `<vs:Sidebar ItemsSource="{Binding Pages}" SelectedItem="{Binding Page}"
            IconBinding="{Binding Icon}" TitleBinding="{Binding Name}" GroupBinding="{Binding Group}"/>`,
  },
  SidebarItem: {
    base: 'ListBoxItem', web: 'Sidebar',
    summary: 'One page in a Sidebar.',
    use: 'Inside a Sidebar with fixed pages.',
    not: 'On its own.',
    props: {
      Icon: ['string', null, 'The name of the icon.'],
      Title: ['string', null, 'The name of the page.'],
      Detail: ['string', null, 'A count or short summary at the end.'],
      Group: ['string', null, 'The group. A heading appears above the first item of each.'],
    },
    example: `<vs:SidebarItem Icon="cpu" Title="Processes" Detail="312" Group="System"/>`,
  },
  Table: {
    base: 'TemplatedControl', web: 'Table',
    summary: 'Rows and columns from a list: sorting by header, one or several rows selected, column widths that people can drag, keyboard, a header that stays, and only the visible rows drawn.',
    use: 'For lists with two or more values per row, up to many thousands of rows.',
    not: 'For names and values; use DetailList.',
    content: 'The columns.',
    props: {
      ItemsSource: ['list', null, 'The rows. An observable list is followed as it changes.'],
      SelectedItem: ['object', null, 'The selected row, or the first of several.', 'TwoWay'],
      Multiple: ['bool', false, 'Whether several rows can be selected, with Shift, Ctrl and Ctrl A. They are in SelectedItems.'],
      SortColumn: ['Column', null, 'The column the rows are sorted by.', 'TwoWay'],
      SortDescending: ['bool', false, 'Sorts from high to low.', 'TwoWay'],
      RowHeight: ['double', 36, 'The height of a row.'],
      RowMenu: ['flyout', null, 'The menu of a row, by right click. Its lines bind to the item of the row.'],
      RowShare: ['binding', null, 'A share from 0 to 1, shown as a bar behind the row.'],
      EmptyTitle: ['string', 'Nothing here', 'What an empty table says.'],
      EmptyMessage: ['string', null, 'Why it is empty.'],
    },
    events: { Activated: 'A row was double-clicked, or Enter was pressed on it.', SelectionChanged: 'Other rows were selected.' },
    example: `<vs:Table ItemsSource="{Binding Processes}" SelectedItem="{Binding Selected}">
  <vs:Column Title="Name" Binding="{Binding Name}" Width="2*"/>
  <vs:Column Title="Memory" Binding="{Binding Memory}" Format="{}{0:N0} KB" IsNumber="True" Width="120"/>
</vs:Table>`,
  },
  Column: {
    base: 'StyledElement', web: 'Table',
    summary: 'One column of a Table.',
    use: 'Inside a Table.',
    not: 'Anywhere else.',
    props: {
      Title: ['string', null, 'The header. Shown in capitals.'],
      Binding: ['binding', null, 'What the cells show, and what the column sorts by.'],
      SortBinding: ['binding', null, 'What the column sorts by, when that is not what it shows.'],
      Format: ['string', null, 'How a value is written, such as {}{0:N1} %.'],
      Width: ['GridLength', '*', 'A number of pixels, or a share of what is left such as 2*. A date with a time needs 120, a number with its unit 100, a state 112.'],
      MinWidth: ['double', 48, 'The least width of a column with a share.'],
      IsNumber: ['bool', false, 'Sets the column in digits of one width, against the right edge. The first click sorts from high to low.'],
      Sort: [['None', 'Ascending', 'Descending'], 'None', 'Sorts the table by this column at first.'],
      CanSort: ['bool', true, 'Whether a click on the header sorts.'],
      FirstSort: [['None', 'Ascending', 'Descending'], 'None', 'How the first click on the header sorts. None sorts numbers from high to low, and all else from low to high.'],
      CanResize: ['bool', true, 'Whether people can drag the edge of its header to give it another width. A double click there fits it to its texts.'],
      IsVisible: ['bool', true, 'Shows the column.'],
      CellTemplate: ['template', null, 'Something else than text in the cells.'],
    },
    example: `<vs:Column Title="Started" Binding="{Binding Started}" Format="{}{0:t}" Width="96"/>`,
  },
  Segments: {
    base: 'ListBox', web: 'ButtonGroup',
    summary: 'One choice out of two to five, all in view.',
    use: 'For a mode or a filter, or as the control of a SettingsRow.',
    not: 'For more than five choices, or long names; use a ComboBox. For pages; use a TabControl.',
    content: 'Text, or Segment elements with an icon.',
    props: {
      IconBinding: ['binding', null, 'The name of the icon.'],
      TitleBinding: ['binding', null, 'The text.'],
    },
    example: `<vs:Segments SelectedIndex="0"><vs:Segment Title="List" Icon="list"/><vs:Segment Title="Grid" Icon="grid"/></vs:Segments>`,
  },
  Segment: {
    base: 'ListBoxItem', web: 'ButtonGroup',
    summary: 'One choice in Segments.',
    use: 'Inside Segments.',
    not: 'On its own.',
    props: {
      Icon: ['string', null, 'The name of the icon.'],
      Title: ['string', null, 'The text. Shown in capitals.'],
    },
    example: `<vs:Segment Title="Grid" Icon="grid"/>`,
  },
  ThemeSwitch: {
    base: 'TemplatedControl', web: 'ThemeToggle',
    summary: 'Light, dark or the theme of the computer. Changes the whole app by itself.',
    use: 'In the settings of an app, in a SettingsRow.',
    not: 'As a switch for something else.',
    props: {
      Choice: [['System', 'Light', 'Dark'], 'System', 'The chosen theme. Bind it to keep the choice.', 'TwoWay'],
      ShowText: ['bool', true, 'Shows the names beside the icons.'],
    },
    example: `<vs:ThemeSwitch Choice="{Binding Theme}"/>`,
  },

  // ---------- values ----------
  Stat: {
    base: 'ContentControl', web: 'StatBlock',
    summary: 'One number with its name, unit and change, and room for a chart.',
    use: 'On a dashboard, two to four beside each other in a UniformGrid.',
    not: 'For a row of facts; use Detail.',
    content: 'A LineChart or Meter below the number.',
    props: {
      Title: ['string', null, 'The name of the number. Shown in capitals.'],
      Value: ['object', null, 'The number.'],
      Format: ['string', null, 'How the number is written, such as {}{0:0}.'],
      Unit: ['string', null, 'The unit, small after the number.'],
      Change: ['string', null, 'How it changed, such as +4 %.'],
      ChangeKind: [['Neutral', 'Ok', 'Warn', 'Danger', 'Info'], 'Neutral', 'The colour of the change.'],
      Icon: ['string', null, 'The name of an icon before the title.'],
    },
    example: `<vs:Stat Title="Processor" Value="{Binding Load}" Format="{}{0:0}" Unit="%" Icon="cpu"/>`,
  },
  Meter: {
    base: 'Control', web: 'Progress',
    summary: 'A share as a bar, a row of segments or the three by three loom.',
    use: 'For how full or busy something is. Turns to the warning colours by itself.',
    not: 'For work that finishes; use a ProgressBar.',
    props: {
      Value: ['double', 0, 'The value.'],
      Minimum: ['double', 0, 'The lowest value.'],
      Maximum: ['double', 100, 'The highest value.'],
      Look: [['Bar', 'Segments', 'Loom'], 'Bar', 'How it is drawn.'],
      Count: ['int', 20, 'The number of segments.'],
      WarnAt: ['double', 'NaN', 'From this value on the meter has the warning colour.'],
      DangerAt: ['double', 'NaN', 'From this value on the meter has the danger colour.'],
      Fill: ['brush', null, 'The colour of the used part.'],
      Track: ['brush', null, 'The colour of the rest.'],
    },
    example: `<vs:Meter Value="{Binding DiskUse}" WarnAt="80" DangerAt="95" Look="Segments"/>`,
  },
  LineChart: {
    base: 'Control', web: 'ChartKit',
    summary: 'One to four lines over time, with a grid and numbers. Cheap to redraw every second.',
    use: 'For live values. Give each LineSeries an observable list and add to it.',
    not: 'For parts of a whole, or fewer than about ten values.',
    content: 'The LineSeries.',
    props: {
      Minimum: ['double', 0, 'The value at the bottom.'],
      Maximum: ['double', 100, 'The value at the top. NaN fits the highest value.'],
      Capacity: ['int', 0, 'How many values fit across. With fewer the line grows from the right. 0 fits what there is.'],
      GridLines: ['int', 4, 'The number of steps between the bottom and the top.'],
      Format: ['string', '{0:0}', 'How the numbers at the grid are written.'],
      Labels: ['string', null, 'Texts below the chart from left to right, parted by commas, such as -60 s, -30 s, now.'],
      ShowAxis: ['bool', true, 'Shows the grid, the numbers and the labels. Turn it off for a small line in a Stat.'],
    },
    example: `<vs:LineChart Labels="-60 s, -30 s, now" Capacity="60" Height="200">
  <vs:LineSeries Title="Processor" Values="{Binding Load}"/>
</vs:LineChart>`,
  },
  LineSeries: {
    base: 'StyledElement', web: 'ChartKit',
    summary: 'One line of a LineChart.',
    use: 'Inside a LineChart.',
    not: 'Anywhere else.',
    props: {
      Title: ['string', null, 'The name of the line.'],
      Values: ['numbers', null, 'The values, oldest first. NaN leaves a gap. An observable list is followed as it changes.'],
      Stroke: ['brush', null, 'The colour. By default the chart colours in order.'],
    },
    example: `<vs:LineSeries Title="Memory" Values="{Binding Memory}"/>`,
  },
  ItemNavigator: {
    base: 'TemplatedControl', web: 'ItemNavigator',
    summary: 'Steps through a finite collection with previous and next keys and a visible one-based count.',
    use: 'Beside a selected item, in a card or a detail heading.',
    not: 'For scrolling a list or having many pages to jump to; use Pagination.',
    props: {
      Look: [['Inline', 'Framed'], 'Inline', 'Inline follows the edges of a card or heading; Framed makes a joined navigation instrument.'],
      ItemCount: ['int', 0, 'The number of items. Negative counts are treated as zero.'],
      SelectedIndex: ['int', -1, 'The index of the item, from zero. Empty is -1. Changes stay within the count.', 'TwoWay'],
    },
    example: `<vs:ItemNavigator ItemCount="3" SelectedIndex="1"/>`,
  },
  SpecChip: {
    base: 'ContentControl', web: 'SpecChip',
    summary: 'A small name over its value, for a row of facts.',
    use: 'Two to six beside each other in a horizontal StackPanel.',
    not: 'For a list of facts; use Detail.',
    content: 'Something else than text as the value.',
    props: { Title: ['string', null, 'The name. Shown in capitals.'], Value: ['object', null, 'The value.'] },
    example: `<vs:SpecChip Title="Version" Value="1.4.1"/>`,
  },

  // ---------- states and messages ----------
  Status: {
    base: 'ContentControl', web: 'StatusIndicator',
    summary: 'A coloured dot with a word.',
    use: 'For the state of a device, a service or a row.',
    not: 'As decoration. The word is needed: colour alone does not reach everyone.',
    content: 'The word.',
    props: { Kind: [['Neutral', 'Ok', 'Warn', 'Danger', 'Info'], 'Neutral', 'The colour.'] },
    example: `<vs:Status Kind="Ok">Running</vs:Status>`,
  },
  StatusBar: {
    base: 'ItemsControl', web: 'StatusBar',
    summary: 'The line at the bottom of a window.',
    use: 'In AppWindow.StatusBar, for state that is always true: connection, counts, version.',
    not: 'For a message that passes; use a toast.',
    content: 'Status elements or text, from the left.',
    props: {
      End: ['slot', null, 'What stands at the far end.'],
      Look: [['Bar', 'Float', 'List', 'Plain'], 'Bar', 'How it is drawn. A window sets it for the one in AppWindow.StatusBar.'],
    },
    example: `<vs:StatusBar End="1.4.1"><vs:Status Kind="Ok">Connected</vs:Status><TextBlock Text="312 processes"/></vs:StatusBar>`,
  },
  PlatformBadge: {
    base: 'TemplatedControl', web: 'PlatformBadge',
    summary: 'The mark and name of an operating system.',
    use: 'Where something works on some systems only.',
    not: 'For anything else than a system; use Status or SpecChip.',
    props: { Platform: [['Windows', 'Mac', 'Linux'], 'Windows', 'The system.'] },
    example: `<vs:PlatformBadge Platform="Linux"/>`,
  },
  Seal: {
    base: 'TemplatedControl', web: 'Seal',
    summary: 'A tilted carmine stamp with a kanji.',
    use: 'Once on a page at most, to sign it: an about page, a certificate.',
    not: 'As an icon or a button.',
    props: { Kanji: ['string', '彰', 'One kanji.'] },
    example: `<vs:Seal Kanji="彰"/>`,
  },
  EmptyState: {
    base: 'ContentControl', web: 'EmptyState',
    summary: 'Says why there is nothing to show, and what to do.',
    use: 'In place of an empty list, page or search result, and for an error that stops a page.',
    not: 'While something loads; use a ProgressBar.',
    content: 'One button that leads on.',
    props: {
      Kanji: ['string', '空', 'The kanji of the state: 空 empty, 無 nothing found, 断 error.'],
      Title: ['string', null, 'What is missing.'],
      Message: ['string', null, 'Why, and what helps.'],
    },
    example: `<vs:EmptyState Title="No alerts" Message="Alerts appear here when a value passes its limit.">
  <Button Content="Set limits"/>
</vs:EmptyState>`,
  },
  NotificationList: {
    base: 'ItemsControl', web: 'NotificationCentre',
    summary: 'Messages from a list, with an unread mark, a button that marks all as read, and an empty state.',
    use: 'For messages that stay until they are read.',
    not: 'For one message that passes; use a toast.',
    content: 'Notification elements, when the messages are fixed.',
    props: {
      Title: ['string', 'Notifications', 'The head of the list.'],
      TitleBinding: ['binding', null, 'The title of a message.'],
      MessageBinding: ['binding', null, 'The text of a message.'],
      TimeBinding: ['binding', null, 'When it came.'],
      KindBinding: ['binding', null, 'Its kind: Neutral, Ok, Warn, Danger or Info.'],
      IsReadBinding: ['binding', null, 'Whether it was read. Written back when all are marked.'],
      EmptyText: ['string', 'You have read everything.', 'What the list says without messages.'],
    },
    example: `<vs:NotificationList ItemsSource="{Binding Messages}" TitleBinding="{Binding Title}"
                     TimeBinding="{Binding Time}" IsReadBinding="{Binding IsRead}"/>`,
  },
  Notification: {
    base: 'TemplatedControl', web: 'NotificationCentre',
    summary: 'One message in a NotificationList.',
    use: 'Inside a NotificationList with fixed messages.',
    not: 'As a toast.',
    props: {
      Title: ['string', null, 'The title.'],
      Message: ['string', null, 'The text.'],
      Time: ['object', null, 'When it came.'],
      Kind: [['Neutral', 'Ok', 'Warn', 'Danger', 'Info'], 'Neutral', 'The colour of its icon.'],
      IsRead: ['bool', false, 'Whether it was read. Unread messages have a carmine mark.', 'TwoWay'],
    },
    example: `<vs:Notification Title="Update installed" Time="09:12" Kind="Ok"/>`,
  },
  Toast: {
    base: 'TemplatedControl', web: 'Toast',
    summary: 'A short message that passes.',
    use: 'After something the user did. In an AppWindow call Toast.Show(this, "Saved"). To take it back: Toast.Show(this, "3 files deleted", action: "Undo", act: Restore).',
    not: 'For anything that needs an answer; use Dialog.',
    props: {
      Title: ['string', null, 'What happened.'],
      Message: ['string', null, 'More, in one sentence.'],
      Kind: [['Neutral', 'Ok', 'Warn', 'Danger', 'Info'], 'Neutral', 'The colour of its icon.'],
      Action: ['object', null, 'What stands at its end, such as a way to undo.'],
    },
    example: `<vs:Toast Title="Saved" Kind="Ok"/>`,
  },

  // ---------- files ----------
  FileDrop: {
    base: 'TemplatedControl', web: 'FileDrop',
    summary: 'A well that takes files by drop or by click, and lists them with their progress.',
    use: 'For adding files to something: an upload, an import. Handle Added, then set Progress and call Done or Fail on each file.',
    not: 'For one path in a form; use a TextBox with a button that shows a FilePicker.',
    props: {
      Accept: ['string', null, 'The types it takes, such as Images: .png .jpg; Archives: .zip. All when it is not set.'],
      MaxSize: ['double', 'NaN', 'The largest file, in megabytes.'],
      Multiple: ['bool', true, 'Takes more than one file. Without it a new file replaces the last one.'],
      Hint: ['string', null, 'A line below, such as PNG, SVG or ZIP, up to 50 MB.'],
    },
    events: { Added: 'Files were added, or Retry was pressed on one. The files are in Files of the event.' },
    example: `<vs:FileDrop Accept="Images: .png .svg; Archives: .zip" MaxSize="50" Hint="PNG, SVG or ZIP, up to 50 MB"/>`,
  },
  Dialog: {
    base: 'ContentControl', web: 'Dialog',
    summary: 'A question or a form over the dimmed page of the window. Dialogs can stack.',
    use: 'For a decision that stops everything else. From code: if (await Dialog.ConfirmAsync(this, "Delete 3 exports?", "You can’t undo this.", "Delete 3 files", danger: true)). For a form: var name = await Dialog.ShowAsync<string>(this, dialog), which waits until dialog.Close(name).',
    not: 'For a message; use Toast. For a long form; use a page. For files; use FilePicker.',
    content: 'What happens, or the fields. It scrolls when the window is too low. A form starts in its first field, a question on its safest button.',
    props: {
      Title: ['string', null, 'The decision, such as Delete 3 exports?'],
      Icon: ['string', null, 'The name of an icon before the title.'],
      Size: [['Small', 'Medium', 'Large', 'Wide'], 'Small', 'The widest it gets.'],
      IsDanger: ['bool', false, 'It can’t be undone: a warning before the title.'],
      Actions: ['controls', null, 'The buttons at the end of the foot, the main one last. One with IsCancel closes the dialog, and Esc presses it. Enter presses the one with IsDefault.'],
      Note: ['object', null, 'What stands at the start of the foot: a hint, a status or a second action.'],
      ShowClose: ['bool', true, 'Whether there is a close button beside the title.'],
      ClosesOutside: ['bool', false, 'Whether a click beside the dialog closes it too.'],
    },
    events: { Dismissing: 'The person closes the dialog without an answer. Set Cancel to keep it open, such as while it saves.' },
    example: `<vs:Dialog Title="Rename recipe" xmlns="https://github.com/avaloniaui" xmlns:vs="urn:vaporsoft">
  <TextBox Text="Neon alley"/>
  <vs:Dialog.Actions><Button Content="Cancel" IsCancel="True"/><Button Content="Rename" Classes="primary" IsDefault="True"/></vs:Dialog.Actions>
</vs:Dialog>`,
  },
  Toolbar: {
    base: 'ItemsControl', web: 'Toolbar',
    summary: 'A bar of tools in groups. When it gets narrow, whole groups move to the next line.',
    use: 'For the tools for the content below it. Give it a name with AutomationProperties.Name.',
    not: 'For the actions of a page; use AppPage.Actions.',
    content: 'ToolGroup elements.',
    props: {},
    example: `<vs:Toolbar AutomationProperties.Name="Drawing">
  <vs:ToolGroup><ToggleButton vs:Icon.Lead="brush" ToolTip.Tip="Brush"/><ToggleButton vs:Icon.Lead="eraser" ToolTip.Tip="Eraser"/></vs:ToolGroup>
  <vs:ToolGroup Stretch="True" MaxWidth="320"><TextBlock Classes="note" Text="Size"/><Slider Minimum="1" Maximum="64"/></vs:ToolGroup>
  <vs:ToolGroup AtEnd="True"><Button Classes="primary" Content="Save"/></vs:ToolGroup>
</vs:Toolbar>`,
  },
  ToolGroup: {
    base: 'ItemsControl', web: 'Toolbar',
    summary: 'Tools that belong together in a Toolbar. They stay on one line.',
    use: 'In a Toolbar, one for each kind of tool.',
    not: 'For one choice out of a few with names; use Segments, which can stand in a group.',
    content: 'Buttons and toggle buttons with an icon, a slider, a field, a short text.',
    props: {
      Stretch: ['bool', false, 'Takes the space that is left on its line, up to its MaxWidth. The last tool in it gets wider. One on a line.'],
      AtEnd: ['bool', false, 'Stands at the far end of its line, with the groups after it.'],
    },
    example: `<vs:ToolGroup><Button vs:Icon.Lead="undo" ToolTip.Tip="Undo"/><Button vs:Icon.Lead="redo" ToolTip.Tip="Redo"/></vs:ToolGroup>`,
  },
  PixelCanvas: {
    base: 'TemplatedControl', web: 'PixelCanvas',
    summary: 'A picture pixel by pixel, to look at or to draw on: zoom, pan, a grid and a backdrop.',
    use: 'In an editor and a viewer for small pictures. The wheel zooms at the pointer, + - and 0 zoom, the arrows and the middle button pan. For drawing handle StrokeStarted, StrokeMoved and StrokeEnded, change your bitmap and call Refresh().',
    not: 'For a picture that only has to be seen; use Image.',
    props: {
      Source: ['bitmap', null, 'The picture. Its size in pixels is the size of the canvas.'],
      Layers: ['list', null, 'More bitmaps over it, such as a selection. Each covers the whole picture.'],
      Zoom: ['double', 1, 'How much larger than when it just fits.', 'TwoWay', 'KeepZoom'],
      MaxZoom: ['double', 16, 'The most it zooms.'],
      Pan: ['vector', null, 'How far the picture is moved from the middle.', 'TwoWay'],
      PanWith: [['Middle', 'MiddleAndRight', 'Any'], 'MiddleAndRight', 'The mouse buttons that pan. The others draw.'],
      ShowGrid: ['bool', false, 'Lines between the pixels, once they are large enough.'],
      Backdrop: [['Checker', 'Light', 'Dark', 'None'], 'Checker', 'What shows through a transparent picture.'],
      CheckerSize: ['int', 1, 'How many pixels of the picture a square of the checkerboard covers.'],
      Overlay: ['object', null, 'A control over the picture for what the app draws itself. Bind to Frame, which says where the pixels are.'],
    },
    events: { StrokeStarted: 'A button was pressed on the picture. X and Y are the pixel.', StrokeMoved: 'The stroke came to another pixel.', StrokeEnded: 'The button was let go.', StrokeCancelled: 'Esc was pressed or the pointer was lost: take back what was drawn.' },
    example: `<vs:PixelCanvas Source="{Binding Picture}" Zoom="{Binding Zoom}" ShowGrid="{Binding Grid}"/>`,
  },
  Gallery: {
    base: 'ListBox', web: 'Gallery',
    summary: 'Pictures or cards in as many columns as fit. Only the tiles in view exist, so it can hold many thousands.',
    use: 'For a folder of pictures, or a set to choose from.',
    not: 'For values to compare; use Table. For a few cards; use CardGrid.',
    content: 'An ItemTemplate says what a tile shows.',
    props: {
      TileWidth: ['double', 128, 'The width of a tile.'],
      TileHeight: ['double', 128, 'The height of a tile.'],
      Spacing: ['double', 8, 'The space between two tiles.'],
      Stretch: ['bool', false, 'Makes the tiles wider, so that they fill the width.'],
    },
    events: { Activated: 'A tile was double-clicked, or Enter was pressed on it.' },
    example: `<vs:Gallery ItemsSource="{Binding Pictures}" SelectedItem="{Binding Selected}" TileWidth="120" TileHeight="144"/>`,
  },
  ViewFrame: {
    base: 'ContentControl', web: 'ViewFrame',
    summary: 'A frame around a 3D view: a drag turns the model, the wheel zooms at the pointer, and buttons show its sides. Your view draws what the angles say.',
    use: 'For one model that people look at from all sides.',
    not: 'For flat pictures; use PixelCanvas.',
    content: 'The control that draws. It redraws on ViewChanged.',
    props: {
      Yaw: ['double', 0, 'How far around the model, in degrees from 0 to 360. 90 is its right side.', 'TwoWay', 'CoerceYaw'],
      Pitch: ['double', 0, 'How far above the model, in degrees from -89 to 89.', 'TwoWay', 'CoercePitch'],
      Zoom: ['double', 1, 'How large the model is.', 'TwoWay', 'CoerceZoom'],
      Offset: ['vector', null, 'How far the model is moved to the right and down, in heights of the view.', 'TwoWay'],
      MinZoom: ['double', 0.25, 'The smallest zoom.'],
      MaxZoom: ['double', 8, 'The largest zoom.'],
      IsTurning: ['bool', false, 'Turns the model by itself. It stands still while it is hidden or held, and where less motion is wanted.', 'TwoWay'],
      TurnSpeed: ['double', 30, 'How many degrees it turns in a second.'],
      ShowTools: ['bool', true, 'Shows the buttons below the view.'],
    },
    events: { ViewChanged: 'The camera changed: draw again.' },
    example: `<vs:ViewFrame Yaw="30" Pitch="20" Height="280" HorizontalContentAlignment="Center" AutomationProperties.Name="Box"><vs:Icon Kind="cube" Size="96" VerticalAlignment="Center"/></vs:ViewFrame>`,
  },
  ChoiceCards: {
    base: 'ListBox', web: 'ChoiceCards',
    summary: 'Two to four ways to do something as cards, one of them chosen.',
    use: 'When each choice needs a name and a sentence, such as the presets of an export.',
    not: 'For short names; use Segments. For more than about four; use RadioButton.',
    content: 'ChoiceCard elements, or items with the bindings.',
    props: {
      TitleBinding: ['binding', null, 'The name of a choice.'],
      TextBinding: ['binding', null, 'What it does.'],
      IconBinding: ['binding', null, 'The name of its icon.'],
      MinCardWidth: ['double', 160, 'The least width of a card. With less room they stand below each other.'],
    },
    example: `<vs:ChoiceCards SelectedIndex="0"><vs:ChoiceCard Title="Blank" Text="Start with nothing." Icon="file"/><vs:ChoiceCard Title="From a picture" Text="Take its size and colors." Icon="image"/></vs:ChoiceCards>`,
  },
  ChoiceCard: {
    base: 'ListBoxItem', web: 'ChoiceCards',
    summary: 'One choice of ChoiceCards.',
    use: 'Inside ChoiceCards.',
    not: 'Anywhere else.',
    props: {
      Title: ['string', null, 'Its name.'],
      Text: ['string', null, 'What it does, in a sentence.'],
      Icon: ['string', null, 'The name of its icon.'],
    },
    example: `<vs:ChoiceCard Title="Blank" Text="Start with nothing." Icon="file"/>`,
  },
  PackageCard: {
    base: 'ItemsControl', web: 'PackageCard',
    summary: 'What a package holds: its name, its size, and a part for each kind of file with its count.',
    use: 'Before an export or an upload, so that people see what goes out.',
    not: 'For files to choose from; use Table.',
    content: 'PackagePart elements, or items with the bindings.',
    props: {
      Title: ['string', null, 'The name of the package.'],
      Size: ['string', null, 'How large it is.'],
      SizeTip: ['string', null, 'How the size came about, in a tooltip.'],
      IsPending: ['bool', false, 'The size is not known for sure yet.'],
      TitleBinding: ['binding', null, 'The name of a part.'],
      DetailBinding: ['binding', null, 'Its count.'],
      IconBinding: ['binding', null, 'The name of its icon.'],
      Lines: ['int', 2, 'How many lines of parts a page has. 0 shows all.'],
      MinPartWidth: ['double', 160, 'The least width of a part.'],
      Footer: ['object', null, 'What stands below the parts, such as a note.'],
    },
    example: `<vs:PackageCard Title="cards.zip" Size="4.2 MB"><vs:PackagePart Title="cards/" Detail="120"/><vs:PackagePart Title="rarity.csv" Detail="1"/></vs:PackageCard>`,
  },
  PackagePart: {
    base: 'TemplatedControl', web: 'PackageCard',
    summary: 'One kind of file in a PackageCard.',
    use: 'Inside a PackageCard.',
    not: 'Anywhere else.',
    props: {
      Title: ['string', null, 'Its name. One that ends in / is a folder, one with an extension gets the icon of its type.'],
      Detail: ['string', null, 'Its count.'],
      Icon: ['string', null, 'The name of another icon.'],
    },
    example: `<vs:PackagePart Title="cards/" Detail="120"/>`,
  },
  CompareView: {
    base: 'TemplatedControl', web: 'CompareView',
    summary: 'Two sets of values beside each other. It finds what was changed, added and removed, whatever the order.',
    use: 'For two states of one thing, such as two snapshots or settings before and after.',
    not: 'For two texts or two pictures; there is a snippet for each.',
    props: {
      Before: ['list', null, 'The names and values from before: a dictionary, pairs, tuples, or a DetailSet with Detail elements.'],
      After: ['list', null, 'The names and values from after.'],
      BeforeTitle: ['string', 'Before', 'The heading of the first values.'],
      AfterTitle: ['string', 'After', 'The heading of the second values.'],
      OnlyChanges: ['bool', false, 'Hides what is the same. People can switch it.', 'TwoWay'],
    },
    example: `<vs:CompareView Before="{Binding First}" After="{Binding Second}" BeforeTitle="Monday" AfterTitle="Today"/>`,
  },
  TipPanel: {
    base: 'TemplatedControl', web: 'TipPanel',
    summary: 'A few set amounts, a field for an own one, a message, and a button that names the amount. A wrong amount cannot go out.',
    use: 'For a tip or a gift.',
    not: 'For the price of something; a price is not up to the buyer.',
    props: {
      Title: ['string', 'Leave a tip', 'The heading.'],
      Amounts: ['string', '2 4 8 16', 'The set amounts, with spaces between them.'],
      Amount: ['decimal', 0, 'The amount that is chosen. 0 is none.', 'TwoWay'],
      Format: ['string', '${0}', 'How an amount is written, such as {}{0} €.'],
      Min: ['decimal', 1, 'The smallest amount.'],
      Max: ['decimal', 500, 'The largest amount.'],
      AllowOwn: ['bool', true, 'Has a field for an own amount.'],
      Message: ['string', null, 'What people write with it.', 'TwoWay'],
      Note: ['string', null, 'A line below the button, such as who takes the payment.'],
      IsSending: ['bool', false, 'The payment is on its way, so the button waits.'],
    },
    events: { Sent: 'The button was pressed with an amount that can be paid. The payment is up to you.' },
    example: `<vs:TipPanel Amount="4" Note="Paid with Stripe"/>`,
  },
  LockedContent: {
    base: 'ContentControl', web: 'LockedContent',
    summary: 'Covers something, and says why and how to open it. What is covered cannot be reached by Tab, the mouse or a screen reader.',
    use: 'For what comes with a tier or an account.',
    not: 'To keep a secret: do not load what people may not have yet, and show something else below the cover.',
    content: 'What is covered.',
    props: {
      IsLocked: ['bool', true, 'Covers the content.'],
      Title: ['string', null, 'What it takes, such as For supporters.'],
      Reason: ['string', null, 'A sentence about it.'],
      Action: ['string', null, 'The text of the button. Without one there is no button.'],
    },
    events: { ActionClick: 'The button that opens it was pressed.' },
    example: `<vs:LockedContent Title="For supporters" Reason="Source files come with the Patron tier." Action="See the tiers"><TextBlock Classes="body" Text="Preview"/></vs:LockedContent>`,
  },
  RangeSlider: {
    base: 'TemplatedControl', web: 'RangeSlider',
    summary: 'Two values on one track: from and to.',
    use: 'For a range where the feel matters more than the numbers, such as the brightness that a mark may have.',
    not: 'For one value; use Slider. For two dates; use DateField with IsRange.',
    props: {
      Minimum: ['double', 0, 'The lowest value.'],
      Maximum: ['double', 100, 'The highest value.'],
      Start: ['double', 0, 'Where the range starts. It never goes past End.', 'TwoWay'],
      End: ['double', 100, 'Where the range ends. It never goes past Start.', 'TwoWay'],
      Step: ['double', 0, 'The values it stops at, counted from Minimum. 0 for every value.'],
      SmallChange: ['double', 1, 'How far an arrow key goes.'],
      LargeChange: ['double', 10, 'How far Page Up and Page Down go.'],
      Track: ['brush', null, 'What the track shows, such as the colours that it goes through. What is outside the range gets paler.'],
    },
    example: `<vs:RangeSlider Minimum="0" Maximum="100" Start="{Binding Darkest}" End="{Binding Lightest}"/>`,
  },
  SizeField: {
    base: 'TemplatedControl', web: 'SizeField',
    summary: 'A width and a height in whole numbers, with a link that keeps their ratio.',
    use: 'For the size of a picture or a canvas.',
    not: 'For one number; use NumericUpDown.',
    props: {
      PixelWidth: ['int', 32, 'The width, from 1 on.', 'TwoWay'],
      PixelHeight: ['int', 32, 'The height, from 1 on.', 'TwoWay'],
      IsLinked: ['bool', true, 'Whether one side follows the other when it is typed. Sizes that the app sets are left alone.', 'TwoWay'],
      Maximum: ['int', 16384, 'The longest that a side can be.'],
    },
    example: `<vs:SizeField PixelWidth="{Binding Width}" PixelHeight="{Binding Height}"/>`,
  },
  ColorPicker: {
    base: 'TemplatedControl', web: 'ColorPicker',
    summary: 'Any color: a square, a strip for the hue, a hex field and saved colors.',
    use: 'For a free color, in a panel or in the Flyout of a button.',
    not: 'For one of a few colors; use a ListBox of them.',
    props: {
      Color: ['color', '#A11F31', 'The color. Its opacity stays as it is.', 'TwoWay'],
      Swatches: ['list', null, 'Saved colors: a list of Color. An ObservableCollection can change while it is open.'],
      CanKeep: ['bool', false, 'Whether a button adds the color to Swatches, or takes it out when it is there.'],
    },
    example: `<vs:ColorPicker Color="{Binding Paint}" Swatches="{Binding Saved}" CanKeep="True"/>`,
  },
  FilePicker: {
    base: 'TemplatedControl', web: 'FilePicker',
    summary: 'The files of the computer: places, folders, search, sorting and types, to open, save or choose a folder.',
    use: 'From code: var paths = await FilePicker.ShowAsync(this, new() { Accept = "Images: .png .jpg" }). It is empty when the person cancels.',
    not: 'For files dropped onto the app; use FileDrop. In a browser or on a phone, which have a picker of their own; use the StorageProvider.',
    props: {
      Mode: [['Open', 'Save', 'Folder'], 'Open', 'What it is for.'],
      Path: ['string', null, 'The folder it is in. Starts in the home folder.', 'TwoWay'],
      Accept: ['string', null, 'The types to choose from, such as Images: .png .jpg; Documents: .pdf. In Save the first one is added to a name without it.'],
      Multiple: ['bool', false, 'Whether more than one file can be opened.'],
      FileName: ['string', null, 'The name in the field: what to save as.', 'TwoWay'],
      Title: ['string', null, 'The title of the window that ShowAsync opens, when Open file, Save as or Choose a folder does not say enough.'],
    },
    events: { Accepted: 'Open, Save or Choose was pressed. The paths are in Paths of the event.', Cancelled: 'Cancel or Esc was pressed.' },
    example: `<vs:FilePicker Mode="Save" FileName="report.pdf" Accept="PDF: .pdf"/>`,
  },
  KeyCaps: {
    base: 'TemplatedControl', web: 'Kbd',
    summary: 'A shortcut drawn as keys, with icons for the mouse, the arrows and the special keys.',
    use: 'Beside an action, in a hint and in a list of shortcuts.',
    not: 'In a menu; a MenuItem shows its InputGesture by itself.',
    props: {
      Text: ['string', null, 'The shortcut: Ctrl Shift Z, Ctrl+K, Alt ↑↓, ⌘N, Middle drag, Wheel up. Mod is Ctrl, and ⌘ on a Mac. The words or, then and and stand between keys.'],
      Look: [['Key', 'Flat', 'Ink', 'Cap', 'Text'], 'Key', 'How the keys are drawn.'],
    },
    example: `<vs:KeyCaps Text="Ctrl Shift Z"/>`,
  },
  SearchField: {
    base: 'TextBox', web: 'SearchField',
    summary: 'A field to search with: an icon, its shortcut, a button that clears it, and Esc to clear.',
    use: 'Above a list, a tree or a page. Bind Text and filter as it changes.',
    not: 'For a value of a form; use a TextBox.',
    props: { Shortcut: ['string', null, 'The keys that go to the field from anywhere in the window, such as Mod K or /. Shown in the field while it is empty.'] },
    example: `<vs:SearchField Text="{Binding Query}" PlaceholderText="Search recipes" Shortcut="Mod K"/>`,
  },
  Icon: {
    base: 'Control', web: 'Glyphs',
    summary: 'An icon by name, in the colour of the text around it.',
    use: 'For every icon. Names are in the icon list; file types, folders, places and apps have a prefix: file/pdf, folder/music, place/trash, app/akira-win.',
    not: 'For a picture; use Image.',
    props: {
      Kind: ['string', null, 'The name of the icon, such as search. An unknown name draws a crossed box and writes the closest name to the log.'],
      Size: ['double', 16, 'Its width and height. Up to 20 it uses the drawing made for 16 pixels.'],
    },
    example: `<vs:Icon Kind="search"/>`,
  },
  // ---------- the controls that draw themselves, in kit-drawn.mjs ----------
  ...DRAWN,
};

// Allowed values used by more than one property become one enum.
export const ENUMS = {
  'Neutral,Ok,Warn,Danger,Info': ['StatusKind', 'What a state means.', ['Nothing special.', 'Good or done.', 'Needs attention.', 'Wrong or failed.', 'Worth knowing.']],
  'System,Lines,Bench,Tray,Chamber,Rack,Section,Slide': ['WindowLook', 'The seven windows.', ['The one for the computer the app runs on: Tray, Chamber or Bench.', 'For tiling and light Linux desktops: boxes drawn with one line, their names on it.', 'For GNOME: one calm bar with the pages in the middle, and the open files under it.', 'For Windows: the page is a sheet in a tray, with the pages down the left.', 'For macOS: a side panel that floats inside the window and holds its keys.', 'After the Unity launcher: places flush with the left edge, under a thin panel.', 'Our own: it opens like a section of vaporsoft.dev, with a big title and a numbered pager.', 'Our own: the page between four crop marks, and one instrument over it.']],
  'Auto,All,Close,None': ['WindowKeys', 'The keys of a window: minimise, maximise and close.', ['What the window has by itself.', 'All three.', 'Close alone.', 'None, for a desktop that has keys of its own for this.']],
  'Bar,Float,List,Plain': ['StatusBarLook', 'How a status bar is drawn.', ['Across the foot of a window.', 'A small one that lies on the page.', 'One fact below the other.', 'Only its words, where something else draws the frame.']],
  'System,Light,Dark': ['ThemeChoice', 'The theme of an app.', ['The theme of the computer.', 'Always light.', 'Always dark.']],
  'Bar,Segments,Loom': ['MeterLook', 'How a meter is drawn.', ['One bar.', 'A row of segments.', 'Three by three squares.']],
  'Inline,Framed': ['ItemNavigatorLook', 'How item navigation fits its surface.', ['Count flush with its leading edge, actions on the other edge.', 'Joined instrument strip with a centred count and actions at the ends.']],
  'None,Ascending,Descending': ['SortOrder', 'How a column is sorted.', ['Not.', 'From low to high.', 'From high to low.']],
  'Open,Save,Folder': ['FilePickerMode', 'What a file picker is for.', null], // in shared/Files.cs
  'Small,Medium,Large,Wide': ['DialogSize', 'How wide a dialog gets.', ['420, for a question.', '520, for a few fields.', '640, for a form.', '800, for a form in two columns or a table.']],
  'Middle,MiddleAndRight,Any': ['CanvasPan', 'The mouse buttons that move a picture.', ['The middle one.', 'The middle and the right one.', 'Every one, for a picture to look at.']],
  'Checker,Light,Dark,None': ['CanvasBackdrop', 'What shows through a transparent picture.', ['A checkerboard.', 'White.', 'Near black.', 'The background of the canvas.']],
  'Key,Flat,Ink,Cap,Text': ['KeyLook', 'How the keys of a shortcut are drawn.', ['On a frame with a thicker lower edge.', 'With an even frame, for menus and tables.', 'On an ink plate, for a first start and an empty state.', 'As a large key with its name in the corner, for a list of shortcuts.', 'As text with a line below, for running text.']],
  'Windows,Mac,Linux': ['Platform', 'An operating system.', ['Windows.', 'macOS.', 'Linux.']],
  ...DRAWN_ENUMS,
};

// Avalonia's own controls that the theme styles. Only what is special here is
// listed: everything else works as Avalonia documents it.
//   classes  name: what it does, set as Classes="primary small"
export const PLATFORM_CONTROLS = {
  Button: {
    web: 'Button', summary: 'A button. Its text is shown in capitals.', use: 'For an action. One primary button per view.', not: 'For going to a page; use Sidebar. For one choice out of a few; use Segments.',
    classes: { primary: 'The one main action of the view.', ghost: 'No frame, for small actions in rows and bars.', outline: 'A second brand action beside a primary one.', ink: 'The main action on a photo or a carmine ground.', danger: 'Cannot be undone.', 'danger-quiet': 'A quieter button for the same.', small: '28 high.', large: '40 high.' },
    props: { 'vs:Icon.Lead': 'The name of an icon before the text. With only an icon the button is square; give it a ToolTip.Tip, which is also its accessible name.' },
    example: '<Button Classes="primary" vs:Icon.Lead="save" Content="Save" Command="{Binding Save}"/>',
  },
  DropDownButton: { summary: 'A button that opens a menu.', use: 'For three or more actions that belong together.', not: 'For choosing a value; use ComboBox.', classes: 'Button', example: '<DropDownButton Content="Export"><DropDownButton.Flyout><MenuFlyout><MenuItem Header="PNG" Icon="image"/></MenuFlyout></DropDownButton.Flyout></DropDownButton>' },
  ToggleButton: { summary: 'A button that stays down.', use: 'In toolbars, for a mode such as bold.', not: 'For a setting; use ToggleSwitch.', classes: 'Button', example: '<ToggleButton vs:Icon.Lead="pushpin" ToolTip.Tip="Keep on top" IsChecked="{Binding Pinned}"/>' },
  ToggleSwitch: { web: 'Choice', summary: 'On or off, at once.', use: 'For a setting that works without saving, in a SettingsRow.', not: 'In a form with a save button; use CheckBox.', example: '<ToggleSwitch IsChecked="{Binding AutoStart}"/>' },
  CheckBox: { web: 'Choice', summary: 'One thing that is on, off or mixed.', use: 'In forms, and for several choices out of a list.', not: 'For a setting that works at once; use ToggleSwitch.', example: '<CheckBox Content="Remember me" IsChecked="{Binding Remember}"/>' },
  RadioButton: { web: 'Choice', summary: 'One choice out of a few, each on a line.', use: 'When every choice needs a sentence.', not: 'For short names; use Segments. For more than about seven; use ComboBox.', example: '<RadioButton GroupName="plan" Content="Every day"/>' },
  TextBox: {
    web: ['TextField', 'TextArea'], summary: 'A field for text. With AcceptsReturn="True" it is a text area.', use: 'For names, paths and numbers.', not: 'For a value out of a list; use ComboBox. To search; use SearchField.',
    props: { PlaceholderText: 'What to type, shown while the field is empty.', 'vs:Icon.Lead': 'The name of an icon in the field, such as folder.', PasswordChar: 'Hides the text, such as •.' },
    example: '<TextBox vs:Icon.Lead="folder" PlaceholderText="Folder" Text="{Binding Folder}"/>',
  },
  ComboBox: { web: 'Select', summary: 'One choice out of a list that opens.', use: 'For more than five choices, or long names.', not: 'For two to five short names; use Segments.', example: '<ComboBox ItemsSource="{Binding Intervals}" SelectedItem="{Binding Interval}"/>' },
  Slider: { web: 'Slider', summary: 'A value in a range.', use: 'When the feel matters more than the number.', not: 'For an exact number; use NumericUpDown. For two ends; use RangeSlider.', props: { 'vs:SliderTrack.Brush': 'What the track shows, such as the colours that it goes through.' }, example: '<Slider Minimum="0" Maximum="100" Value="{Binding Volume}"/>' },
  NumericUpDown: { web: 'NumberStepper', summary: 'A number with up and down keys.', use: 'For an exact number.', not: 'For text; use TextBox.', example: '<NumericUpDown Value="{Binding Seconds}" Minimum="1" Maximum="60"/>' },
  TabControl: { web: 'Tabs', summary: 'Two to six views of the same thing.', use: 'Inside a page.', not: 'For the pages of an app; use Sidebar.', example: '<TabControl><TabItem Header="Overview"/><TabItem Header="Files"/></TabControl>' },
  ListBox: { web: 'List', summary: 'A list of simple rows with a selection.', use: 'For one text per row.', not: 'For values to compare; use Table.', example: '<ListBox ItemsSource="{Binding Names}" SelectedItem="{Binding Name}"/>' },
  TreeView: {
    web: 'TreeView', summary: 'Things inside things, such as folders and files.', use: 'For two or more levels.', not: 'For one level; use ListBox.',
    props: { 'vs:Icon.Lead': 'On a TreeViewItem: the name of an icon before its text.' },
    example: '<TreeView><TreeViewItem Header="Cards" vs:Icon.Lead="folder" IsExpanded="True"><TreeViewItem Header="cover.png" vs:Icon.Lead="image"/></TreeViewItem></TreeView>',
  },
  GridSplitter: { web: 'SplitPane', summary: 'A handle between two columns or rows of a Grid, to share the room between them.', use: 'In a column or a row of its own that is Auto.', not: 'Without a MinWidth or MinHeight on both sides.', example: '<Grid ColumnDefinitions="240,Auto,*"><TextBlock Classes="body" Text="Start"/><GridSplitter Grid.Column="1" AutomationProperties.Name="Width of the list"/><TextBlock Grid.Column="2" Classes="body" Text="End"/></Grid>' },
  'vs:Reorder': {
    web: 'Reorder', summary: 'Lets people put the rows of a ListBox, a TreeView or a Table in another order: by dragging, or with Alt+Up and Alt+Down.', use: 'When the order means something, such as layers.', not: 'For a table that is sorted.',
    props: { 'vs:Reorder.IsEnabled': 'On the list.', 'vs:Reorder.Moved': 'The event on the list. Move the item yourself, such as with list.Move(e.From, e.To).', 'vs:Reorder.IsGrip': 'On a part of the row. The rows are then dragged by it alone.', 'vs:Reorder.CanMove': 'On a ListBoxItem or a TreeViewItem, False for one that stays.' },
    example: '<ListBox ItemsSource="{Binding Layers}" vs:Reorder.IsEnabled="True"/>',
  },
  PipsPager: { web: 'Pager', summary: 'A dot for each page.', use: 'For three to ten pages that people leaf through.', not: 'For more pages; show the number of the page.', example: '<PipsPager NumberOfPages="5" SelectedPageIndex="{Binding Page}"/>' },
  Expander: { web: 'Accordion', summary: 'A box that opens.', use: 'For something few people need.', not: 'In settings; use SettingsRow.Details.', example: '<Expander Header="Advanced"><TextBlock Classes="body" Text="More"/></Expander>' },
  ProgressBar: { web: 'Progress', summary: 'Work that ends.', use: 'While something loads or runs. Without a measure set IsIndeterminate.', not: 'For how full something is; use Meter.', example: '<ProgressBar Value="{Binding Percent}"/>' },
  Menu: { web: 'Menu', summary: 'The menus of a window.', use: 'In AppWindow.Menu.', not: 'For the actions of one thing; use ContextMenu.', example: '<Menu><MenuItem Header="_File"><MenuItem Header="_Open" Icon="folder-open" InputGesture="Ctrl+O"/><Separator/><MenuItem Header="_Quit"/></MenuItem></Menu>' },
  ContextMenu: { web: 'Menu', summary: 'The actions of a thing, by right click.', use: 'On rows and tiles. The same actions must be elsewhere too.', not: 'As the only way to an action.', example: '<Border.ContextMenu><ContextMenu><MenuItem Header="Copy" Icon="copy"/><MenuItem Header="Delete" Icon="trash" Classes="danger"/></ContextMenu></Border.ContextMenu>' },
  MenuItem: { web: 'Menu', summary: 'One line of a menu.', use: 'In Menu, ContextMenu and MenuFlyout.', not: 'On its own.', classes: { danger: 'Cannot be undone.' }, props: { Icon: 'The name of an icon.', InputGesture: 'The shortcut, such as Ctrl+S.', ToggleType: 'CheckBox or Radio, for a line with a mark.' }, example: '<MenuItem Header="Copy" Icon="copy" InputGesture="Ctrl+C"/>' },
  ToolTip: { web: 'Tooltip', summary: 'A short name or hint on hover and focus.', use: 'ToolTip.Tip on every button with only an icon.', not: 'For anything people must read.', example: '<Button vs:Icon.Lead="refresh" ToolTip.Tip="Refresh"/>' },
  TextBlock: {
    summary: 'Text. A class sets its style, a second one its colour.', use: 'For all text. Never set a font, a size or a colour by hand.', not: 'For a page title; use AppPage.',
    classes: {
      h1: 'Large title, on a start page.', h2: 'Title.', h3: 'Small title, above a group.', lead: 'An opening sentence.', body: 'Running text.', small: 'Small running text.', row: 'The main text of a row, 13 px.', note: 'Help under it, 12 px.', key: 'The name of a value, 10 px mono. Use vs:Capitals.Text to show it in capitals.', value: 'A value, 12 px mono.', mono: 'Code and paths.',
      strong: 'Heavier.', ink: 'The main text colour.', soft: 'A softer one.', mute: 'The quietest.', carmine: 'The brand colour.', ok: 'Good.', warn: 'Needs attention.', danger: 'Wrong.', info: 'Worth knowing.', invert: 'On an ink ground.',
    },
    props: { 'vs:Capitals.Text': 'The text, shown in the capitals of the language.', 'vs:Trim.Tip': 'With TextTrimming: shows cut text in full in a tooltip.' },
    example: '<TextBlock Classes="value ok" Text="Running"/>',
  },
};
