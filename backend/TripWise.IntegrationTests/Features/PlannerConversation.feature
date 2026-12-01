Feature: Keep the AI chat
  As a traveler
  I want my chats with the AI to be saved
  So that I can continue them later on any device

  Background:
    Given a trip "Tokyo" from 2021-05-01 to 2021-05-03 exists

  Scenario: A trip's chat is saved
    When I save the trip chat "User: Plan day 1 | Assistant: Done."
    Then the response status is 204
    And the trip chat is "User: Plan day 1 | Assistant: Done."

  Scenario: A trip without a chat has an empty chat
    When I get the trip chat
    Then the response status is 200
    And the trip chat is ""

  Scenario: Saving an empty chat clears it
    Given I saved the trip chat "User: Plan day 1 | Assistant: Done."
    When I save the trip chat ""
    Then the trip chat is ""

  Scenario: Only the latest 60 messages are kept
    When I save a trip chat with 70 messages
    Then the trip chat has 60 messages ending with "message 70"

  Scenario: Deleting the trip deletes its chat
    Given I saved the trip chat "User: Plan day 1 | Assistant: Done."
    When I delete the trip
    Then the response status is 204
    And no chat is stored for the deleted trip

  Scenario: The new trip chat is kept apart from trip chats
    Given I saved the trip chat "User: Plan day 1 | Assistant: Done."
    When I save the new trip chat "User: Kyoto in May"
    Then the new trip chat is "User: Kyoto in May"
    And the trip chat is "User: Plan day 1 | Assistant: Done."

  Scenario: An unknown trip has no chat
    When I get the chat of an unknown trip
    Then the response status is 404

  Scenario: A message that is too long is rejected
    When I save a trip chat with a message of 8001 characters
    Then the response status is 400
