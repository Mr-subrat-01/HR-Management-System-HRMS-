$(document).ready(function () {
  loadAllNotifications();

  $(".filter-btn").click(function () {
    $(".filter-btn").removeClass("active");
    $(this).addClass("active");
    const filter = $(this).data("filter");
    filterNotifications(filter);
  });
});
function loadAllNotifications() {
  $.ajax({
    url: "/api/NotificationApi/all",
    type: "GET",
    success: function (response) {
      if (response.success) {
        renderNotifications(response.data);
      }
    },
    error: function () {
      $("#loadingState").hide();
      $("#emptyState").show();
    },
  });
}

function renderNotifications(notifications) {
  const listContainer = $("#notificationList");
  listContainer.empty();

  if (notifications.length === 0) {
    $("#emptyState").show();
    return;
  }

  $("#emptyState").hide();

  notifications.forEach(function (notification) {
    const item = createNotificationItem(notification);
    listContainer.append(item);
  });
}

function createNotificationItem(notification) {
  const isUnread = !notification.isRead;
  const timeAgo = getTimeAgo(notification.createdOn);
  const iconClass =
    notificationIcons[notification.relatedEntity] || "fas fa-bell";
  return `
                <li class="notification-item ${isUnread ? "unread" : ""}"
                    data-id="${notification.id}"
                    data-read="${notification.isRead}"
                    onclick="handleNotificationClick('${notification.relatedEntityId}')"
                    >
                    <div class="notification-icon">
                        <i class="${iconClass}"></i>
                    </div>
                    <div class="notification-content">
                        <p class="notification-message">${notification.message}</p>
                        <div class="notification-meta">
                            <span class="notification-time">
                                <i class="far fa-clock"></i>
                                ${timeAgo}
                            </span>
                            ${isUnread ? '<span class="notification-badge">New</span>' : ""}
                        </div>
                    </div>
                    <div class="notification-actions" onclick="event.stopPropagation();">
                        ${
                          isUnread
                            ? `
                            <button class="action-icon-btn" onclick="markAsRead('${notification.id}')" title="Mark as read">
                                <i class="fas fa-check"></i>
                            </button>
                        `
                            : ""
                        }
                        <button class="action-icon-btn delete-btn" onclick="deleteNotification('${notification.id}')" title="Delete">
                            <i class="fas fa-trash"></i>
                        </button>
                    </div>
                </li>
            `;
}

function handleNotificationClick(notificationId) {
  console.log("Clicked notification:", notificationId);
}

function markAsRead(notificationId) {
  $.ajax({
    url: "/api/NotificationApi/mark-as-read",
    type: "POST",
    headers: {
      RequestVerificationToken: $(
        'input[name="__RequestVerificationToken"]',
      ).val(),
    },
    data: { notificationId: notificationId },
    success: function (response) {
      if (response.success) {
        iziToast.success({
          title: "Success",
          message: "Notification marked as read!",
        });
        loadAllNotifications();
      } else {
        console.error("Failed to mark notification as read");
      }
    },
  });
}

function markAllAsRead() {
  if (
    $(".notification-item").length === 0 ||
    $('.notification-item[data-read="false"]').length === 0
  ) {
    iziToast.info({
      title: "Info",
      message: "No unread notifications to mark as read!",
    });
    return;
  }
  iziToast.question({
    timeout: false,
    close: true,
    overlay: true,
    displayMode: "once",
    title: "Mark All as Read",
    message: "Are you sure you want to mark all notifications as read?",
    position: "center",
    buttons: [
      [
        "<button><b>Yes</b></button>",
        function (instance, toast) {
          instance.hide(
            {
              transitionOut: "fadeOut",
            },
            toast,
          );
          performMarkAllAsRead();
        },
      ],
      [
        "<button>Cancel</button>",
        function (instance, toast) {
          instance.hide(
            {
              transitionOut: "fadeOut",
            },
            toast,
          );
        },
      ],
    ],
  });
}

const performMarkAllAsRead = () => {
  $.ajax({
    url: "/api/NotificationApi/mark-all-as-read",
    type: "POST",
    headers: {
      RequestVerificationToken: $(
        'input[name="__RequestVerificationToken"]',
      ).val(),
    },
    success: function (response) {
      if (response.success) {
        iziToast.success({
          title: "Success",
          message: response.message,
        });
        loadAllNotifications();
      } else {
        console.error("Failed to mark notification as read");
      }
    },
  });
};

function clearAllNotifications() {
  if ($(".notification-item").length === 0) {
    iziToast.info({
      title: "Info",
      message: "No notifications to clear!",
    });
    return;
  }
  iziToast.question({
    timeout: false,
    close: true,
    overlay: true,
    displayMode: "once",
    title: "Clear All Notifications",
    message: "Are you sure you want to clear all notifications?",
    position: "center",
    buttons: [  
      [
        "<button><b>Yes</b></button>",
        function (instance, toast) {
          instance.hide(
            {
              transitionOut: "fadeOut", 
            },
            toast,
          );
          $.ajax({
            url: "/api/NotificationApi/clear-all",
            type: "POST",
            headers: {
              RequestVerificationToken: $(
                'input[name="__RequestVerificationToken"]',
              ).val(),
            },
            success: function (response) {
              if (response.success) {
                iziToast.success({
                  title: "Success",
                  message: response.message,
                });
                loadAllNotifications();
              }
            },
          });
        }
      ],
      [
        "<button>Cancel</button>",
        function (instance, toast) {  
          instance.hide(
            {
              transitionOut: "fadeOut",
            },
            toast,
          );
        }
      ],
    ],
  });
}

function deleteNotification(notificationId) {
  iziToast.question({
    timeout: false,
    close: true,
    overlay: true,
    displayMode: "once",
    title: "Delete Notification",
    message: "Are you sure you want to delete this notification?",
    position: "center",
    buttons: [
      [
        "<button><b>Yes</b></button>",
        function (instance, toast) {
          instance.hide(
            {
              transitionOut: "fadeOut",
            },
            toast,
          );
          $.ajax({
            url: "/api/NotificationApi/delete",
            type: "POST",
            headers: {
              RequestVerificationToken: $(
                'input[name="__RequestVerificationToken"]',
              ).val(),
            },
            data: { notificationId: notificationId },
            success: function (response) {
              if (response.success) {
                iziToast.success({
                  title: "Success",
                  message: "Notification deleted successfully!",
                });
                loadAllNotifications();
              }
            },
          });
        },
      ],
      [
        "<button>Cancel</button>",
        function (instance, toast) {
          instance.hide(
            {
              transitionOut: "fadeOut",
            },
            toast,
          );
        },
      ],
    ],
  });
}

function filterNotifications(filter) {
  if (filter === "all") {
    $(".notification-item").show();
  } else if (filter === "unread") {
    $(".notification-item").hide();
    $('.notification-item[data-read="false"]').show();
  } else if (filter === "read") {
    $(".notification-item").hide();
    $('.notification-item[data-read="true"]').show();
  }
  if ($(".notification-item:visible").length === 0) {
    $("#emptyState").show();
  } else {
    $("#emptyState").hide();
  }
}
