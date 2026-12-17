using SpareParts.Desktop.Wpf.Helpers;
using SpareParts.Desktop.Wpf.Media;
using SpareParts.Domain.Communications;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace SpareParts.Desktop.Wpf.ViewModels
{
    /// <summary>
    /// The WhatsApp chats: the list, the open chat and the writing box. The server is asked for a small
    /// version value every few seconds, and the chats are loaded again only when it changed.
    /// </summary>
    public sealed class WhatsAppChatsViewModel : WhatsAppViewModelBase
    {
        private const int ChatLimit = 200;
        private const int FirstMessages = 150;
        private const int AllMessages = 500;
        private const int MaxPhotos = 10;
        private const int MinPhoneDigits = 7;
        private static readonly TimeSpan CheckEvery = TimeSpan.FromSeconds(4);
        private static readonly TimeSpan ClockStep = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan SearchPause = TimeSpan.FromMilliseconds(300);

        private readonly ICrudApiClient _api;
        private readonly Action<string, int> _openPerson;
        private readonly Func<DateTime> _now;
        private readonly WhatsAppMediaStore _store;
        private readonly WhatsAppVoicePlayer _player;
        private readonly Dictionary<string, WhatsAppConversationItemViewModel> _chatItems = [];
        private readonly Dictionary<string, WhatsAppDraft> _drafts = [];
        private readonly Dictionary<int, WhatsAppMessageItemViewModel> _bubbles = [];
        private readonly Dictionary<int, WhatsAppPhotoViewModel> _photos = [];
        private readonly Dictionary<string, WhatsAppDayItemViewModel> _days = [];
        private readonly List<CommunicationConversationMessageDto> _sending = [];
        private DispatcherTimer? _checkTimer;
        private DispatcherTimer? _clockTimer;
        private DispatcherTimer? _searchTimer;
        private List<CommunicationConversationDto>? _rows;
        private List<CommunicationConversationMessageDto>? _messages;
        private CommunicationConversationDto? _lastOpened;
        private string? _version;
        private string _phone = string.Empty;
        private string _newPersonName = string.Empty;
        private string _search = string.Empty;
        private string _activeSearch = string.Empty;
        private WhatsAppChatFilter _filter;
        private WhatsAppReplyTime _replyTime = new(WhatsAppReplyState.Never, 0, "0:00", string.Empty);
        private WhatsAppDraft _draft = new();
        private string _error = string.Empty;
        private string _composerProblem = string.Empty;
        private bool _isLinked = true;
        private bool _isLive;
        private bool _isWatched;
        private bool _isChecking;
        private bool _isAddingChat;
        private string _newName = string.Empty;
        private string _newPhone = string.Empty;
        private string _newProblem = string.Empty;
        private int _messageLimit = FirstMessages;
        private int _listRequest;
        private int _threadRequest;
        private int _sendsUnderWay;
        private int _nextLocalId = -1;
        private int _lastShownId;
        private DateTime _shownDay;

        public WhatsAppChatsViewModel(ICrudApiClient api, Action<string, int> openPerson, Func<DateTime>? now = null)
        {
            _api = api;
            _openPerson = openPerson;
            _now = now ?? (() => DateTime.Now);
            _store = new WhatsAppMediaStore(api);
            _player = new WhatsAppVoicePlayer(_store);
            _shownDay = _now().Date;
            OpenChatCommand = new RelayCommand(chat => Open(((WhatsAppConversationItemViewModel)chat!).Phone));
            SendCommand = new RelayCommand(_ => _ = SendAsync(), _ => Draft.CanSend);
            RetryCommand = new RelayCommand(bubble => _ = RetryAsync((WhatsAppMessageItemViewModel)bubble!));
            LoadOlderCommand = new RelayCommand(_ => _ = LoadOlderAsync());
            RemovePhotoCommand = new RelayCommand(photo => Draft.Photos.Remove((ChatPhotoFile)photo!));
            OpenPersonCommand = new RelayCommand(_ => _openPerson(PersonKind, PersonId!.Value), _ => CanOpenPerson);
            NewChatCommand = new RelayCommand(_ => ShowNewChat());
            CancelNewChatCommand = new RelayCommand(_ => IsAddingChat = false);
            StartChatCommand = new RelayCommand(_ => StartNewChat());
        }

        /// <summary>A message was added at the end of the open chat. True when the shop wrote it.</summary>
        public event Action<bool>? MessageAdded;

        /// <summary>Another chat was opened.</summary>
        public event Action? ChatOpened;

        public ICommand OpenChatCommand { get; }

        public ICommand SendCommand { get; }

        public ICommand RetryCommand { get; }

        public ICommand LoadOlderCommand { get; }

        public ICommand RemovePhotoCommand { get; }

        public ICommand OpenPersonCommand { get; }

        public ICommand NewChatCommand { get; }

        public ICommand CancelNewChatCommand { get; }

        public ICommand StartChatCommand { get; }

        public ObservableCollection<WhatsAppConversationItemViewModel> Chats { get; } = [];

        /// <summary>Day lines and bubbles of the open chat.</summary>
        public ObservableCollection<object> Thread { get; } = [];

        /// <summary>Photos of the open chat, newest first.</summary>
        public ObservableCollection<WhatsAppPhotoViewModel> Gallery { get; } = [];

        public string Search
        {
            get => _search;
            set
            {
                if (Set(ref _search, value ?? string.Empty))
                {
                    _searchTimer ??= Timer(SearchPause, () => _ = SearchAsync());
                    _searchTimer.Stop();
                    _searchTimer.Start();
                }
            }
        }

        public WhatsAppChatFilter Filter
        {
            get => _filter;
            set
            {
                if (Set(ref _filter, value))
                {
                    ShowChats();
                }
            }
        }

        public int UnreadChats => _rows?.Count(row => row.UnreadCount > 0) ?? 0;

        public bool HasUnreadChats => UnreadChats > 0;

        public string ListNote => _rows == null ? (_error.Length > 0 ? string.Empty : "Loading chats…")
            : Chats.Count > 0 ? string.Empty
            : _activeSearch.Length > 0 ? "No chat matches your search."
            : _filter switch
            {
                WhatsAppChatFilter.Unread => "No unread chats.",
                WhatsAppChatFilter.Clients => "No chats with clients yet.",
                WhatsAppChatFilter.Suppliers => "No chats with suppliers yet.",
                _ => "No chats yet. Press New chat to write to someone."
            };

        public bool HasChat => _phone.Length > 0;

        public string ThreadNote => !HasChat ? string.Empty
            : _messages == null ? "Loading messages…"
            : Thread.Count == 0 ? "No messages yet. Write the first one below."
            : string.Empty;

        public bool HasOlder => _messages != null && _messages.Count >= _messageLimit && _messageLimit < AllMessages;

        public string PersonName => WhatsAppText.DisplayName(KnownName, _phone);

        public string? PersonInitials => WhatsAppText.Initials(KnownName);

        /// <summary>Empty when the number already stands where the name would be.</summary>
        public string PersonPhone => KnownName.Length > 0 ? WhatsAppText.FormatPhone(_phone) : string.Empty;

        public bool IsPersonRightToLeft => WhatsAppText.IsRightToLeft(PersonName);

        public string PersonTag => PersonKind switch { "Customer" => "CLIENT", "Supplier" => "SUPPLIER", _ => string.Empty };

        public bool HasPersonTag => PersonTag.Length > 0;

        public bool CanOpenPerson => HasPersonTag && PersonId != null;

        public string OpenPersonText => PersonKind == "Supplier" ? "OPEN SUPPLIER" : "OPEN CLIENT";

        public WhatsAppReplyTime ReplyTime
        {
            get => _replyTime;
            private set
            {
                if (Set(ref _replyTime, value))
                {
                    Raise(nameof(ReplyWarning));
                    Raise(nameof(HasReplyWarning));
                }
            }
        }

        public string ReplyWarning => HasChat && _messages != null ? ReplyTime.ClosedText : string.Empty;

        public bool HasReplyWarning => ReplyWarning.Length > 0;

        public WhatsAppDraft Draft
        {
            get => _draft;
            private set => Set(ref _draft, value);
        }

        public string ComposerProblem
        {
            get => _composerProblem;
            private set
            {
                Set(ref _composerProblem, value);
                Raise(nameof(HasComposerProblem));
            }
        }

        public bool HasComposerProblem => ComposerProblem.Length > 0;

        public bool IsLinked
        {
            get => _isLinked;
            private set => Set(ref _isLinked, value);
        }

        public string Error
        {
            get => _error;
            private set
            {
                Set(ref _error, value);
                Raise(nameof(HasError));
                Raise(nameof(ListNote));
            }
        }

        public bool HasError => Error.Length > 0;

        public bool IsAddingChat
        {
            get => _isAddingChat;
            private set => Set(ref _isAddingChat, value);
        }

        public string NewName
        {
            get => _newName;
            set => Set(ref _newName, value ?? string.Empty);
        }

        public string NewPhone
        {
            get => _newPhone;
            set
            {
                if (Set(ref _newPhone, value ?? string.Empty))
                {
                    NewProblem = string.Empty;
                }
            }
        }

        public string NewProblem
        {
            get => _newProblem;
            private set
            {
                Set(ref _newProblem, value);
                Raise(nameof(HasNewProblem));
            }
        }

        public bool HasNewProblem => NewProblem.Length > 0;

        /// <summary>
        /// True while the app window is the one in front. A chat left open behind other windows has not been
        /// read yet, so it keeps counting as new until somebody comes back to it.
        /// </summary>
        public bool IsWatched
        {
            get => _isWatched;
            set
            {
                if (Set(ref _isWatched, value) && value && _messages != null)
                {
                    _ = LoadAsync(() => MarkReadAsync(_phone, _messages), "Could not mark this chat as read.");
                }
            }
        }

        private CommunicationConversationDto? OpenRow
            => _rows?.FirstOrDefault(row => row.RecipientPhone == _phone)
                ?? (_lastOpened?.RecipientPhone == _phone ? _lastOpened : null);

        private string KnownName => OpenRow?.RecipientName is { Length: > 0 } name ? name : _newPersonName;

        private string PersonKind => OpenRow?.RecipientKind ?? "Manual";

        private int? PersonId => OpenRow?.RecipientId;

        /// <summary>Called when the chats come on the screen. Nothing is asked from the server while they are hidden.</summary>
        public void Start()
        {
            if (_isLive)
            {
                return;
            }

            _isLive = true;
            _version = null;
            _checkTimer ??= Timer(CheckEvery, () => _ = CheckAsync());
            _clockTimer ??= Timer(ClockStep, ShowTime);
            _checkTimer.Start();
            _clockTimer.Start();
            ShowTime();
            _ = CheckAsync();
        }

        /// <summary>Called when the chats are hidden or the window is minimised.</summary>
        public void Pause()
        {
            _isLive = false;
            _checkTimer?.Stop();
            _clockTimer?.Stop();
        }

        public void StopVoice() => _player.Stop();

        /// <summary>Asks whether anything changed, and loads the chats again when it did.</summary>
        public async Task CheckAsync()
        {
            // A message on its way would otherwise show twice: once from here and once from the server.
            if (_isChecking || _sendsUnderWay > 0)
            {
                return;
            }

            _isChecking = true;
            try
            {
                var state = await _api.GetAsync<WhatsAppChatStateDto>("api/communications/whatsapp/state");
                IsLinked = state.IsLinked;
                if (state.Version != _version)
                {
                    _version = state.Version;
                    await RefreshAsync();
                }
            }
            catch (Exception exception)
            {
                _version = null;
                Error = Explain(exception, "Could not load the chats.");
            }
            finally
            {
                _isChecking = false;
            }
        }

        public void Open(string phone, string name = "")
        {
            _player.Stop();
            _phone = phone;
            _newPersonName = name;
            _messageLimit = FirstMessages;
            _threadRequest++;
            _messages = null;
            _lastOpened = _rows?.FirstOrDefault(row => row.RecipientPhone == phone);
            _lastShownId = 0;
            _bubbles.Clear();
            _photos.Clear();
            _days.Clear();
            Thread.Clear();
            Gallery.Clear();
            Draft = DraftOf(phone);
            ComposerProblem = string.Empty;
            ShowPerson();
            ChatOpened?.Invoke();
            if (phone.Length > 0)
            {
                _ = LoadAsync(LoadMessagesAsync, "Could not open this chat.");
            }
        }

        public async Task AddPhotosAsync(IEnumerable<string> paths)
        {
            foreach (var path in paths)
            {
                if (!await AddPhotoAsync(() => ChatPhotoFile.Open(path)))
                {
                    return;
                }
            }
        }

        public Task AddPictureAsync(BitmapSource picture)
        {
            picture.Freeze();
            return AddPhotoAsync(() => ChatPhotoFile.FromPicture(picture));
        }

        /// <summary>Several photos go out as several WhatsApp messages; the words travel with the first one.</summary>
        public async Task SendAsync()
        {
            var draft = Draft;
            if (!draft.CanSend || !HasChat)
            {
                return;
            }

            var phone = _phone;
            var name = KnownName is { Length: > 0 } known ? known : "Customer";
            var text = draft.Text.Trim();
            var photos = draft.Photos.ToList();
            var waiting = photos.Count == 0
                ? [Waiting(phone, text, null)]
                : photos.Select((photo, index) => Waiting(phone, index == 0 ? text : string.Empty, photo)).ToList();
            _drafts.Remove(phone);
            Draft = DraftOf(phone);
            ComposerProblem = string.Empty;
            _sending.AddRange(waiting);
            _sendsUnderWay++;
            ShowThread();

            var sent = 0;
            var realPhone = phone;
            var problem = string.Empty;
            try
            {
                foreach (var message in waiting)
                {
                    var photo = photos.Count == 0 ? null : photos[sent];
                    var response = await _api.PostAsync<SendBusinessMessageResponse>("api/communications/send", Request(phone, name, message.Body, photo));
                    realPhone = response.RecipientPhone is { Length: > 0 } ? response.RecipientPhone : realPhone;
                    sent++;
                }
            }
            catch (Exception exception)
            {
                problem = Explain(exception, "The message could not be sent.");

                // Nothing is lost: what did not go out comes back into the writing box.
                DraftOf(phone).PutBack(waiting[sent].Body, photos.Skip(sent).ToList());
            }

            _sendsUnderWay--;
            Follow(phone, realPhone);
            _sending.RemoveAll(waiting.Contains);
            await RefreshAsync();
            if (problem.Length > 0 && (_phone == phone || _phone == realPhone))
            {
                ComposerProblem = problem;
            }
        }

        public async Task RetryAsync(WhatsAppMessageItemViewModel bubble)
        {
            var message = _messages?.FirstOrDefault(row => row.Id == bubble.Id);
            if (message == null)
            {
                return;
            }

            message.Status = "Sending";
            ShowThread();
            var problem = string.Empty;
            try
            {
                await _api.PostAsync($"api/communications/messages/{bubble.Id}/retry", new { });
            }
            catch (Exception exception)
            {
                problem = Explain(exception, "Could not send the message again.");
            }

            await RefreshAsync();
            if (problem.Length > 0)
            {
                Error = problem;
            }
        }

        public Task LoadOlderAsync()
        {
            _messageLimit = AllMessages;
            return LoadAsync(LoadMessagesAsync, "Could not load older messages.");
        }

        /// <summary>The big view of this chat's photos, starting at the one that was clicked.</summary>
        public WhatsAppPhotoViewerViewModel CreateViewer(WhatsAppPhotoViewModel photo, string? userName)
            => new(
                Gallery.Contains(photo) ? Gallery.Reverse().ToList() : [photo],
                photo,
                _store,
                PersonName,
                PersonInitials,
                WhatsAppText.Initials(userName),
                _now);

        private async Task SearchAsync()
        {
            _searchTimer!.Stop();
            _activeSearch = _search.Trim();
            await LoadAsync(LoadChatsAsync, "Could not search the chats.");
        }

        private async Task LoadAsync(Func<Task> load, string fallback)
        {
            try
            {
                await load();
            }
            catch (Exception exception)
            {
                Error = Explain(exception, fallback);
            }
        }

        private async Task RefreshAsync()
        {
            try
            {
                await LoadChatsAsync();
                await LoadMessagesAsync();
                Error = string.Empty;
            }
            catch (Exception exception)
            {
                _version = null;
                Error = Explain(exception, "Could not load the chats.");
                ShowThread();
            }
        }

        private async Task LoadChatsAsync()
        {
            var request = ++_listRequest;
            var route = $"api/communications/conversations?take={ChatLimit}";
            if (_activeSearch.Length > 0)
            {
                route += $"&search={Uri.EscapeDataString(_activeSearch)}";
            }

            var rows = await _api.GetAllAsync<CommunicationConversationDto>(route);
            if (request != _listRequest)
            {
                return;
            }

            _rows = rows;

            // A search can hide the open chat from the list; its name must stay on the screen.
            _lastOpened = rows.FirstOrDefault(row => row.RecipientPhone == _phone) ?? _lastOpened;
            ShowChats();
            ShowPerson();
        }

        private async Task LoadMessagesAsync()
        {
            var phone = _phone;
            if (phone.Length == 0)
            {
                return;
            }

            var request = ++_threadRequest;
            var rows = await _api.GetAllAsync<CommunicationConversationMessageDto>(
                $"api/communications/messages?phone={Uri.EscapeDataString(phone)}&take={_messageLimit}");
            if (request != _threadRequest || phone != _phone)
            {
                return;
            }

            _messages = rows;
            Follow(phone, rows.Count > 0 ? rows[^1].RecipientPhone : phone);
            ShowThread();
            await MarkReadAsync(_phone, rows);
        }

        private async Task MarkReadAsync(string phone, List<CommunicationConversationMessageDto> rows)
        {
            var lastId = rows.Count == 0 ? 0 : rows.Max(row => row.Id);
            var chat = _rows?.FirstOrDefault(row => row.RecipientPhone == phone);
            if (!_isLive || !_isWatched || lastId <= 0 || chat?.UnreadCount == 0)
            {
                return;
            }

            await _api.PostAsync("api/communications/conversations/read", new MarkConversationReadRequest { Phone = phone, LastMessageId = lastId });
            var row = _rows?.FirstOrDefault(item => item.RecipientPhone == phone);
            if (row != null)
            {
                row.UnreadCount = 0;
                ShowChats();
            }
        }

        // A number typed as 03 884 219 belongs to +9613884219: move to the real chat, with what was written.
        private void Follow(string from, string to)
        {
            if (string.IsNullOrEmpty(to) || to == from || _phone != from || _rows?.Any(row => row.RecipientPhone == from) == true)
            {
                return;
            }

            _phone = to;
            _lastOpened = _rows?.FirstOrDefault(row => row.RecipientPhone == to);
            if (_drafts.Remove(from, out var draft))
            {
                _drafts[to] = draft;
            }

            foreach (var message in _sending.Where(message => message.RecipientPhone == from))
            {
                message.RecipientPhone = to;
            }

            Draft = DraftOf(to);
            ShowPerson();
        }

        private void ShowChats()
        {
            var now = _now();
            var shown = new List<WhatsAppConversationItemViewModel>();
            foreach (var row in _rows ?? [])
            {
                if (_chatItems.TryGetValue(row.RecipientPhone, out var item))
                {
                    item.Update(row, now);
                }
                else
                {
                    item = new WhatsAppConversationItemViewModel(row, now);
                    _chatItems[row.RecipientPhone] = item;
                }

                item.IsOpen = row.RecipientPhone == _phone;
                if (Matches(row))
                {
                    shown.Add(item);
                }
            }

            WhatsAppListSync.Apply(Chats, shown);
            Raise(nameof(UnreadChats));
            Raise(nameof(HasUnreadChats));
            Raise(nameof(ListNote));
        }

        private bool Matches(CommunicationConversationDto row) => _filter switch
        {
            WhatsAppChatFilter.Unread => row.UnreadCount > 0,
            WhatsAppChatFilter.Clients => row.RecipientKind == "Customer",
            WhatsAppChatFilter.Suppliers => row.RecipientKind == "Supplier",
            _ => true
        };

        private void ShowThread()
        {
            if (_messages == null)
            {
                return;
            }

            var messages = _messages.Concat(_sending.Where(message => message.RecipientPhone == _phone)).ToList();
            var items = new List<object>();
            foreach (var part in WhatsAppThread.Arrange(messages, _now()))
            {
                items.Add(part.Day == null ? BubbleOf(part.Messages) : DayOf(part.Day));
            }

            WhatsAppListSync.Apply(Thread, items);
            WhatsAppListSync.Apply(Gallery, messages
                .Where(message => message.MediaType == "image" && message.MediaStatus == "Stored")
                .Select(PhotoOf)
                .Reverse()
                .ToList());
            ReplyTime = WhatsAppReplyTime.From(_messages, _now());
            Raise(nameof(ReplyWarning));
            Raise(nameof(HasReplyWarning));
            Raise(nameof(ThreadNote));
            Raise(nameof(HasOlder));

            var last = messages.LastOrDefault();
            if (last != null && last.Id != _lastShownId)
            {
                _lastShownId = last.Id;
                MessageAdded?.Invoke(WhatsAppText.IsOutbound(last));
            }
        }

        private WhatsAppMessageItemViewModel BubbleOf(IReadOnlyList<CommunicationConversationMessageDto> messages)
        {
            if (_bubbles.TryGetValue(messages[0].Id, out var bubble))
            {
                bubble.Update(messages);
                return bubble;
            }

            return _bubbles[messages[0].Id] = new WhatsAppMessageItemViewModel(messages, PhotoOf, _store, _player);
        }

        private WhatsAppPhotoViewModel PhotoOf(CommunicationConversationMessageDto message)
        {
            if (_photos.TryGetValue(message.Id, out var photo))
            {
                photo.Update(message);
                return photo;
            }

            return _photos[message.Id] = new WhatsAppPhotoViewModel(message, _store);
        }

        private WhatsAppDayItemViewModel DayOf(string label)
            => _days.TryGetValue(label, out var day) ? day : _days[label] = new WhatsAppDayItemViewModel(label);

        private void ShowPerson()
        {
            Raise(nameof(HasChat));
            Raise(nameof(PersonName));
            Raise(nameof(PersonInitials));
            Raise(nameof(PersonPhone));
            Raise(nameof(PersonTag));
            Raise(nameof(HasPersonTag));
            Raise(nameof(IsPersonRightToLeft));
            Raise(nameof(CanOpenPerson));
            Raise(nameof(OpenPersonText));
            Raise(nameof(ThreadNote));
            foreach (var chat in Chats)
            {
                chat.IsOpen = chat.Phone == _phone;
            }
        }

        private void ShowTime()
        {
            var now = _now();
            if (_messages != null)
            {
                ReplyTime = WhatsAppReplyTime.From(_messages, now);
            }

            if (now.Date != _shownDay)
            {
                // "Today" became "Yesterday".
                _shownDay = now.Date;
                ShowChats();
                ShowThread();
            }
        }

        private void ShowNewChat()
        {
            NewName = string.Empty;
            NewPhone = string.Empty;
            NewProblem = string.Empty;
            IsAddingChat = true;
        }

        private void StartNewChat()
        {
            if (NewPhone.Count(char.IsDigit) < MinPhoneDigits)
            {
                NewProblem = "Write the full phone number.";
                return;
            }

            IsAddingChat = false;
            Open(NewPhone.Trim(), NewName.Trim());
        }

        private async Task<bool> AddPhotoAsync(Func<ChatPhotoFile> read)
        {
            var draft = Draft;
            ComposerProblem = string.Empty;
            if (draft.Photos.Count >= MaxPhotos)
            {
                ComposerProblem = $"You can send {MaxPhotos} photos at a time.";
                return false;
            }

            try
            {
                draft.Photos.Add(await Task.Run(read));
            }
            catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                ComposerProblem = exception.Message;
            }

            CommandManager.InvalidateRequerySuggested();
            return true;
        }

        private WhatsAppDraft DraftOf(string phone)
        {
            if (!_drafts.TryGetValue(phone, out var draft))
            {
                draft = new WhatsAppDraft();
                _drafts[phone] = draft;
            }

            return draft;
        }

        private CommunicationConversationMessageDto Waiting(string phone, string text, ChatPhotoFile? photo)
        {
            var message = new CommunicationConversationMessageDto
            {
                Id = _nextLocalId--,
                RecipientPhone = phone,
                Direction = "Outbound",
                Status = "Sending",
                Body = text,
                CreatedAt = _now().ToUniversalTime(),
                AttachmentCount = photo == null ? 0 : 1,
                MediaType = photo == null ? null : "image",
                MediaStatus = photo == null ? null : "Sending"
            };
            if (photo != null)
            {
                _photos[message.Id] = new WhatsAppPhotoViewModel(message, _store, photo.Preview);
            }

            return message;
        }

        private static SendBusinessMessageRequest Request(string phone, string name, string text, ChatPhotoFile? photo)
            => new()
            {
                Channel = CommunicationChannel.WhatsApp,
                TemplateKey = CommunicationTemplateKey.FreeText,
                RecipientKind = CommunicationRecipientKind.Manual,
                RecipientPhoneOverride = phone,
                RecipientNameOverride = name,
                MessageBody = text,
                Attachments = photo == null
                    ? []
                    : [new CommunicationAttachmentDto { FileName = photo.FileName, MimeType = photo.MimeType, Base64Content = Convert.ToBase64String(photo.Content) }]
            };

        private static string Explain(Exception exception, string fallback)
            => exception is ApiClientException && !string.IsNullOrWhiteSpace(exception.Message) ? exception.Message : fallback;

        private static DispatcherTimer Timer(TimeSpan every, Action action)
        {
            var timer = new DispatcherTimer { Interval = every };
            timer.Tick += (_, _) => action();
            return timer;
        }
    }
}
