$(document).ready(function () {
  $(".file-input-hidden").on("change", function () {
    const file = this.files[0];
    const cardId = $(this).data("card");
    const statusId = $(this).data("status");
    if (file) {
      const fileSize = (file.size / 1024 / 1024).toFixed(2);

      if (fileSize > 5) {
        iziToast.error({
          title: "Error",
          message: "File size must be less than 5MB",
        });
        $(this).val("");
        return;
      }
      $("#" + cardId).addClass("file-selected");
      $("#" + statusId).html(`✓ Selected: ${file.name} (${fileSize} MB)`);
      $("#" + statusId).css("color", "#28a745");
    } else {
      $("#" + cardId).removeClass("file-selected");
      $("#" + statusId).text("Not uploaded");
      $("#" + statusId).css("color", "");
    }
  });

  $("#profileForm").on("submit", function (e) {
    e.preventDefault();

    const formData = new FormData();
    formData.append("Phone", $("#phone").val());
    formData.append("BankName", $("#bankName").val());
    formData.append("BankAccountNumber", $("#accountNumber").val());
    formData.append("PanNumber", $("#panNumber").val());
    formData.append(
      "AadhaarNumber",
      $("#aadhaarNumber").val().replace(/-/g, ""),
    );
    formData.append("IFSC", $("#ifsc").val());

    const docTypes = [
      "aadhaar",
      "pan",
      "bankPassbook",
      "passport",
      "drivingLicense",
      "education",
      "resume",
      "other",
    ];

    docTypes.forEach(function (docType) {
      const fileInput = $(`#${docType}Doc`)[0];
      if (fileInput.files[0]) {
        formData.append(`${docType}Path`, fileInput.files[0]);
      }
    });

    formData.append(
      "__RequestVerificationToken",
      $('input[name="__RequestVerificationToken"]').val(),
    );

    const submitBtn = $('#profileForm button[type="submit"]');
    disableButton(submitBtn, "Saving...");

    $.ajax({
      url: "/update-profile",
      type: "POST",
      data: formData,
      processData: false,
      contentType: false,
      success: function (response) {
        enableButton(submitBtn);

        if (response.success) {
          iziToast.success({
            title: "Success",
            message: "Profile and documents updated successfully",
          });

          loadProfileData();
        } else {
          iziToast.error({
            title: "Error",
            message: response.message || "Failed to update profile",
          });
        }
      },
      error: function (err) {
        enableButton(submitBtn);
        if (err.responseJSON && err.responseJSON.message) {
          iziToast.error({
            title: "Error",
            message: err.responseJSON.message,
          });
        } else {
          iziToast.error({
            title: "Error",
            message: "Failed to update profile",
          });
        }
      },
    });
  });

  function loadProfileData() {
    $.ajax({
      url: "/get-profile",
      type: "GET",
      success: function (response) {
        if (response.success) {
          const data = response.data;
          $("#employeeName").text(data.name || "");
          $("#employeeEmail").text(data.email || "");
          $("#phone").val(data.phone || "");
          $("#department").text(data.departmentName || "");
          $("#designation").text(data.designationName || "");
          $("#joiningDate").text(
            new Date(data.joiningDate).toLocaleDateString() || "",
          );
          $("#employmentType").text(data.employmentType || "");
          $("#status").text(data.status || "");
          $("#reportingManager").text(data.reportingManagerName || "");
          $("#bankName").val(data.bankName || "");
          $("#accountNumber").val(data.bankAccountNumber || "");
          $("#panNumber").val(data.panNumber || "");
          $("#aadhaarNumber").val(data.aadhaarNumber || "");
          $("#ifsc").val(data.ifsc || "");
          const docTypes = [
            "aadhaar",
            "pan",
            "bankPassbook",
            "passport",
            "drivingLicense",
            "education",
            "resume",
            "other",
          ];
          docTypes.forEach(function (docType) {
            if (data.documents && data.documents[docType]) {
              $(`#${docType}Preview`).show();
              $(`#${docType}Link`).attr("href", data.documents[docType]);
              $(`#${docType}Status`).text("Uploaded").css("color", "#28a745");
            }else{
                $(`#${docType}Preview`).hide();
                $(`#${docType}Status`).text("Not uploaded").css("color", "");
                $(`#${docType}Doc`).val("");
                $(`#${docType}Card`).removeClass("file-selected");
            }
          });
        }
      },
    });
  }

  loadProfileData();
});
