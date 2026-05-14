iziToast.settings({
  timeout: 3000,
  resetOnHover: true,
  position: "topRight",
  transitionIn: "flipInX",
  transitionOut: "flipOutX",
  close: true,
  progressBar: true,
  zindex: 99999999,
});
$(document).ready(function () {
  function toggleDropdown(btnId, dropdownId) {
    $("#" + btnId).click(function (e) {
      e.stopPropagation();

      $(".dropdown-menu")
        .not("#" + dropdownId)
        .removeClass("show");

      $("#" + dropdownId).toggleClass("show");

      if ($(window).width() <= 768) {
        if ($("#" + dropdownId).hasClass("show")) {
          $("#dropdownOverlay").addClass("show");
        } else {
          $("#dropdownOverlay").removeClass("show");
        }
      }
    });
  }
  toggleDropdown("notificationBtn", "notificationDropdown");
  toggleDropdown("messageBtn", "messageDropdown");
  toggleDropdown("userProfileBtn", "userProfileDropdown");

  $(document).click(function () {
    $(".dropdown-menu").removeClass("show");
    $("#dropdownOverlay").removeClass("show");
  });

  $("#dropdownOverlay").click(function () {
    $(".dropdown-menu").removeClass("show");
    $(this).removeClass("show");
  });

  $(".dropdown-menu").click(function (e) {
    e.stopPropagation();
  });

  $("#menuToggle, #sidebarOverlay").click(function () {
    $("#sidebar, #sidebarOverlay").toggleClass("active");
  });

  var path = window.location.pathname;
  $(".menu-item").each(function () {
    if ($(this).attr("href") === path) {
      $(".menu-item").removeClass("active");
      $(this).addClass("active");
    }
  });
  
  setInterval(notificationHandler, 30000);
  notificationHandler();
});

notificationHandler = () => {
  $.get("/api/NotificationApi/unread-count", function (res) {
    $("#unread-count").text(res.data);
  });
  $.get("/api/NotificationApi/recent", function (res) {
    let notificationList = "";
    if (res.data.length === 0) {
      notificationList = `<p class="text-center my-2">No new notifications</p>`;
      $("#recentNotificationList").html(notificationList);
      $("#all-notification-btn").hide();
      return;
    }else{
      $("#all-notification-btn").show();
      res.data.forEach((notification) => {
        notificationList += `
           <a href="${notificationLinks[notification.relatedEntity]}" class="dropdown-item ${notification.isRead ? "" : "unread"}">
              <div class='item-icon ${notificationColors[notification.relatedEntity] || "bg-primary"}'>
                   <i class='${notificationIcons[notification.relatedEntity] || "fas fa-bell"}'></i>
              </div>
              <div class="item-content">
                  <p><strong>${notification.message}</strong></p>
                  <span class="time">${getTimeAgo(notification.createdOn)}</span>
              </div>
          </a>
        `;
      });
      $("#recentNotificationList").html(notificationList);
    }
  });
};
function disableButton(buttonElement, loadingText = "Saving...") {
  $(buttonElement)
    .prop("disabled", true)
    .data("original-html", $(buttonElement).html())
    .html(`<i class="fas fa-spinner fa-spin"></i> ${loadingText}`);
}
function enableButton(buttonElement) {
  $(buttonElement)
    .prop("disabled", false)
    .html($(buttonElement).data("original-html"));
}

const notificationIcons = {
  ProfileUpdate: "fas fa-user-edit",
};

const notificationColors = {
  ProfileUpdate: "bg-primary",
};
const notificationLinks = {
  ProfileUpdate: "/Account/WorkflowHistory",
};
getTimeAgo = (dateTime) => {
  const now = new Date();
  const notificationDate = new Date(dateTime);
  const seconds = Math.floor((now - notificationDate) / 1000);
  if (seconds < 60) return `Just now`;
  const minutes = Math.floor(seconds / 60);
  if (minutes < 60) return `${minutes} minutes ago`;
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return `${hours} hours ago`;
  const days = Math.floor(hours / 24);
  if (days < 7) return `${days} days ago`;
  return new Date(dateTime).toLocaleDateString("en-US", {
    day: "2-digit",
    month: "short",
    year: "numeric",
  });
};
