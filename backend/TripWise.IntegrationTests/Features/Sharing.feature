Feature: Sharing a trip
  As a traveler
  I want to share a trip with friends as editors or viewers
  So that we can plan together

  Background:
    Given a trip "Tokyo" from 2021-05-01 to 2021-05-03 exists

  Scenario: A friend joins as a viewer and can only look
    Given I created a "Viewer" invite link
    When my friend opens the invite link
    Then the response status is 200
    And the invite is for "Tokyo" as "Viewer"
    When my friend accepts the invite
    Then the response status is 200
    And my friend is a "Viewer" of the trip
    And my friend sees the trip as "Viewer" in their list
    And I see the trip as "Owner" in my list
    And my friend can see the schedule
    When my friend adds an activity "Lunch" on 2021-05-01 from 12:00 to 13:00
    Then the response status is 403
    And the error code is "tripReadOnly"

  Scenario: A friend joins as an editor and changes the plan
    Given I created a "Editor" invite link
    And my friend accepted the invite
    When my friend adds an activity "Lunch" on 2021-05-01 from 12:00 to 13:00
    Then the response status is 201

  Scenario: The owner sees the members and changes a role
    Given I created a "Viewer" invite link
    And my friend accepted the invite
    When I make my friend an "Editor"
    Then the response status is 204
    And the members are "Owner (you), Editor"

  Scenario: Removing a friend takes their access away
    Given I created a "Editor" invite link
    And my friend accepted the invite
    When I remove my friend from the trip
    Then the response status is 204
    And my friend cannot see the trip

  Scenario: A friend can leave but cannot manage sharing
    Given I created a "Editor" invite link
    And my friend accepted the invite
    When my friend creates a "Viewer" invite link
    Then the response status is 403
    And the error code is "tripOwnerOnly"
    When my friend leaves the trip
    Then the response status is 204
    And my friend cannot see the trip

  Scenario: A link that was turned off no longer works
    Given I created a "Viewer" invite link
    And I turned the invite link off
    When my friend accepts the invite
    Then the response status is 404
    And the error code is "inviteNotFound"

  Scenario: Only the owner can delete the trip
    Given I created a "Editor" invite link
    And my friend accepted the invite
    When my friend deletes the trip
    Then the response status is 403
    And the error code is "tripOwnerOnly"
