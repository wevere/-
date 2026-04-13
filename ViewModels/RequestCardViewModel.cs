using System;
using System.Collections.ObjectModel;
using System.Linq;
using Nastiks.Helpers;
using Nastiks.Models;
using Nastiks.Services;

namespace Nastiks.ViewModels
{
    public sealed class RequestCardViewModel : ViewModelBase
    {
        private readonly ApplicationContext _services;
        private readonly UserModel _currentUser;
        private RequestModel _request;
        private string _newWorkActionType;
        private string _newWorkComment;
        private string _newWorkImagePath;
        private bool _newWorkIsFinal;
        private string _statusMessage;

        public RequestCardViewModel(ApplicationContext services, UserModel currentUser, int? requestId)
        {
            _services = services;
            _currentUser = currentUser;

            EnergyObjects = new ObservableCollection<EnergyObjectModel>();
            Assignees = new ObservableCollection<UserModel>();
            WorkLogs = new ObservableCollection<WorkLogModel>();
            AvailableStatuses = new ObservableCollection<string>();
            RequestTypes = new ObservableCollection<string>(Catalogs.RequestTypes);
            Priorities = new ObservableCollection<string>(Catalogs.RequestPriorities);
            WorkActionTypes = new ObservableCollection<string>(Catalogs.WorkActionTypes);

            SaveCommand = new RelayCommand(SaveRequest);
            AddWorkLogCommand = new RelayCommand(AddWorkLog);
            BrowseRequestImageCommand = new RelayCommand(BrowseRequestImage);
            BrowseWorkLogImageCommand = new RelayCommand(BrowseWorkLogImage);
            CloseCommand = new RelayCommand(() => CloseRequested?.Invoke(false));

            LoadLookups();

            if (requestId.HasValue)
            {
                LoadRequest(requestId.Value);
            }
            else
            {
                Request = new RequestModel
                {
                    Status = Catalogs.RequestStatusNew,
                    Priority = Catalogs.RequestPriorities[1],
                    RequestType = Catalogs.RequestTypes[0],
                    PlannedDate = DateTime.Today.AddDays(2),
                    CreatedAt = DateTime.Now
                };

                if (EnergyObjects.Count > 0)
                {
                    Request.EnergyObjectId = EnergyObjects[0].Id;
                    Request.EnergyObjectName = EnergyObjects[0].ObjectName;
                    Request.ConsumerName = EnergyObjects[0].ConsumerName;
                }
            }

            NewWorkActionType = WorkActionTypes[0];
            UpdateAllowedStatuses();
        }

        public event Action<bool> CloseRequested;

        public ObservableCollection<EnergyObjectModel> EnergyObjects { get; private set; }
        public ObservableCollection<UserModel> Assignees { get; private set; }
        public ObservableCollection<WorkLogModel> WorkLogs { get; private set; }
        public ObservableCollection<string> AvailableStatuses { get; private set; }
        public ObservableCollection<string> RequestTypes { get; private set; }
        public ObservableCollection<string> Priorities { get; private set; }
        public ObservableCollection<string> WorkActionTypes { get; private set; }

        public RequestModel Request
        {
            get { return _request; }
            set
            {
                if (SetProperty(ref _request, value))
                {
                    UpdateAllowedStatuses();
                    OnPropertyChanged("WindowTitle");
                    OnPropertyChanged("CanEditMainFields");
                    OnPropertyChanged("CanAssignExecutor");
                    OnPropertyChanged("CanAddWorkLog");
                }
            }
        }

        public string NewWorkActionType
        {
            get { return _newWorkActionType; }
            set { SetProperty(ref _newWorkActionType, value); }
        }

        public string NewWorkComment
        {
            get { return _newWorkComment; }
            set { SetProperty(ref _newWorkComment, value); }
        }

        public string NewWorkImagePath
        {
            get { return _newWorkImagePath; }
            set { SetProperty(ref _newWorkImagePath, value); }
        }

        public bool NewWorkIsFinal
        {
            get { return _newWorkIsFinal; }
            set { SetProperty(ref _newWorkIsFinal, value); }
        }

        public string StatusMessage
        {
            get { return _statusMessage; }
            set { SetProperty(ref _statusMessage, value); }
        }

        public RelayCommand SaveCommand { get; private set; }
        public RelayCommand AddWorkLogCommand { get; private set; }
        public RelayCommand BrowseRequestImageCommand { get; private set; }
        public RelayCommand BrowseWorkLogImageCommand { get; private set; }
        public RelayCommand CloseCommand { get; private set; }

        public string WindowTitle
        {
            get { return Request != null && Request.Id > 0 ? "Карточка заявки " + Request.RequestNumber : "Новая заявка"; }
        }

        public bool CanEditMainFields
        {
            get { return _currentUser.Role == Catalogs.RoleAdministrator || _currentUser.Role == Catalogs.RoleDispatcher || Request.Id == 0; }
        }

        public bool CanAssignExecutor
        {
            get { return _currentUser.Role == Catalogs.RoleAdministrator || _currentUser.Role == Catalogs.RoleDispatcher; }
        }

        public bool CanAddWorkLog
        {
            get
            {
                return Request != null
                    && Request.Id > 0
                    && (_currentUser.Role != Catalogs.RoleTechnician || Request.AssignedToUserId == _currentUser.Id);
            }
        }

        private void LoadLookups()
        {
            EnergyObjects.Clear();
            foreach (var item in _services.EnergyObjectService.GetAll().Where(x => x.IsActive))
            {
                EnergyObjects.Add(item);
            }

            Assignees.Clear();
            foreach (var item in _services.UserService.GetActiveExecutors())
            {
                Assignees.Add(item);
            }
        }

        private void LoadRequest(int requestId)
        {
            Request = _services.RequestService.GetById(requestId);
            ReloadWorkLogs();
        }

        private void ReloadWorkLogs()
        {
            WorkLogs.Clear();
            if (Request == null || Request.Id == 0)
            {
                return;
            }

            foreach (var item in _services.WorkLogService.GetByRequest(Request.Id))
            {
                WorkLogs.Add(item);
            }
        }

        private void SaveRequest()
        {
            if (Request == null)
            {
                return;
            }

            if (Request.EnergyObjectId == 0 || string.IsNullOrWhiteSpace(Request.Title) || string.IsNullOrWhiteSpace(Request.RequestType))
            {
                StatusMessage = "Заполните объект, тип и заголовок заявки.";
                return;
            }

            try
            {
                _services.RequestService.Save(Request, _currentUser);
                StatusMessage = "Заявка сохранена.";
                if (Request.Id > 0)
                {
                    LoadRequest(Request.Id);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = "Не удалось сохранить заявку: " + ex.Message;
            }
        }

        private void AddWorkLog()
        {
            if (!CanAddWorkLog)
            {
                StatusMessage = "Сначала сохраните заявку или убедитесь, что она назначена текущему исполнителю.";
                return;
            }

            if (string.IsNullOrWhiteSpace(NewWorkActionType) || string.IsNullOrWhiteSpace(NewWorkComment))
            {
                StatusMessage = "Укажите тип действия и комментарий для журнала работ.";
                return;
            }

            try
            {
                _services.WorkLogService.Add(new WorkLogModel
                {
                    RequestId = Request.Id,
                    UserId = _currentUser.Id,
                    ActionType = NewWorkActionType,
                    CommentText = NewWorkComment,
                    ImagePath = NewWorkImagePath,
                    IsFinal = NewWorkIsFinal
                });

                NewWorkComment = string.Empty;
                NewWorkImagePath = string.Empty;
                NewWorkIsFinal = false;
                ReloadWorkLogs();
                StatusMessage = "Запись журнала добавлена.";
            }
            catch (Exception ex)
            {
                StatusMessage = "Не удалось добавить запись в журнал: " + ex.Message;
            }
        }

        private void BrowseRequestImage()
        {
            var path = _services.FileDialogService.SelectImagePath();
            if (!string.IsNullOrWhiteSpace(path))
            {
                Request.ImagePath = path;
                OnPropertyChanged("Request");
            }
        }

        private void BrowseWorkLogImage()
        {
            var path = _services.FileDialogService.SelectImagePath();
            if (!string.IsNullOrWhiteSpace(path))
            {
                NewWorkImagePath = path;
            }
        }

        private void UpdateAllowedStatuses()
        {
            AvailableStatuses.Clear();
            if (Request == null)
            {
                return;
            }

            var isAssignedExecutor = Request.AssignedToUserId == _currentUser.Id;
            var allowed = Request.Id == 0
                ? (_currentUser.Role == Catalogs.RoleTechnician ? new[] { Catalogs.RequestStatusNew } : Catalogs.RequestStatuses)
                : RequestWorkflowHelper.GetAllowedStatuses(Request.Status, _currentUser.Role, isAssignedExecutor);

            if (!string.IsNullOrWhiteSpace(Request.Status) && !allowed.Contains(Request.Status))
            {
                AvailableStatuses.Add(Request.Status);
            }

            foreach (var status in allowed)
            {
                if (!AvailableStatuses.Contains(status))
                {
                    AvailableStatuses.Add(status);
                }
            }

            if (AvailableStatuses.Count == 0 && !string.IsNullOrWhiteSpace(Request.Status))
            {
                AvailableStatuses.Add(Request.Status);
            }
        }
    }
}
