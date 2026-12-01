Feature: Alternatives
  As a traveler
  I want quick nearby alternatives when a planned place falls through
  So that a closed restaurant or a rainy day does not ruin my plan

  Background:
    Given a trip "Tokyo" from 2021-05-01 to 2021-05-04 exists

  Scenario: Something else suggests nearby places of the same kind, open ones first
    Given the trip has a Sightseeing activity at "fake-senso-ji" on 2021-05-01 from 10:00 to 11:30
    When I look for alternatives to "Senso-ji" because "Other"
    Then the response status is 200
    And the alternatives are "Edo Shitamachi Traditional Crafts Museum, Sumida Aquarium, Tokyo Skytree, Sumida Park"
    And every alternative has a distance, a rating and a Google Maps link
    And the alternative "Edo Shitamachi Traditional Crafts Museum" is about 317 meters away
    And the alternative "Sumida Park" has unknown opening hours

  Scenario: Rainy day alternatives are indoor places
    Given the trip has a Sightseeing activity at "fake-senso-ji" on 2021-05-01 from 10:00 to 11:30
    When I look for alternatives to "Senso-ji" because "Raining"
    Then the response status is 200
    And the alternatives are "Edo Shitamachi Traditional Crafts Museum, EKIMISE Asakusa, Sumida Aquarium"
    And the nearby search asked for "museum, art_gallery, aquarium, shopping_mall" without outdoor places

  Scenario: A closed restaurant is replaced by restaurants open at lunch time
    Given the trip has a Food activity at "fake-daikokuya-tempura" on 2021-05-04 from 12:00 to 13:00
    When I look for alternatives to "Daikokuya Tempura" because "Closed"
    Then the response status is 200
    And the alternatives are "Asakusa Yoroiya Ramen, Cafe Otonova, Asakusa Imahan"
    And every alternative is open at the time of the activity

  Scenario: Places open at the time of the activity come first
    Given the trip has a Food activity at "fake-daikokuya-tempura" on 2021-05-04 from 12:00 to 13:00
    When I look for alternatives to "Daikokuya Tempura" because "Other"
    Then the response status is 200
    And the alternatives are "Asakusa Yoroiya Ramen, Cafe Otonova, Asakusa Imahan, Kamiya Bar, Asakusa Hoppy Street Izakaya"

  Scenario: Places already in the trip are left out
    Given the trip has a Food activity at "fake-daikokuya-tempura" on 2021-05-04 from 12:00 to 13:00
    And the trip has a Food activity at "fake-asakusa-imahan" on 2021-05-03 from 18:00 to 19:30
    When I look for alternatives to "Daikokuya Tempura" because "Other"
    Then the response status is 200
    And the alternatives are "Asakusa Yoroiya Ramen, Cafe Otonova, Kamiya Bar, Asakusa Hoppy Street Izakaya"

  Scenario: An activity without a place is found by its name first
    Given the trip has an activity "Lunch: Senso-ji" on 2021-05-01 from 12:00 to 13:00
    When I look for alternatives to "Lunch: Senso-ji" because "Other"
    Then the response status is 200
    And every alternative has a distance, a rating and a Google Maps link
    And the alternatives do not include "Senso-ji"

  Scenario: Searching around an activity without a place starts where it is
    Given the trip has an activity "Lunch: Senso-ji" on 2021-05-01 from 12:00 to 13:00
    When I ask where to search around "Lunch: Senso-ji"
    Then the response status is 200
    And the search starts at 35.714765, 139.796655

  Scenario: An activity that cannot be found has no alternatives
    Given the trip has an activity "Free time" on 2021-05-01 from 15:00 to 16:00
    When I look for alternatives to "Free time" because "Other"
    Then the response status is 400
    And the error detail is "Could not find where \"Free time\" is. Edit the activity and choose its place."

  Scenario: Alternatives for an unknown activity
    When I look for alternatives to an unknown activity
    Then the response status is 404

  Scenario: Alternatives for an unknown reason
    Given the trip has a Food activity at "fake-daikokuya-tempura" on 2021-05-04 from 12:00 to 13:00
    When I look for alternatives to "Daikokuya Tempura" because "Bored"
    Then the response status is 400

  Scenario: Place search is unavailable
    Given the trip has a Food activity at "fake-daikokuya-tempura" on 2021-05-04 from 12:00 to 13:00
    And place search is unavailable
    When I look for alternatives to "Daikokuya Tempura" because "Closed"
    Then the response status is 502

  Scenario: Choosing an alternative replaces the place and the name only
    Given the trip has a Food activity at "fake-daikokuya-tempura" on 2021-05-04 from 12:00 to 13:00 with notes "Ask for the counter seats"
    When I replace the place of "Daikokuya Tempura" with "fake-asakusa-yoroiya"
    Then the response status is 200
    And the response activity is "Asakusa Yoroiya Ramen" at the place "fake-asakusa-yoroiya"
    And "Asakusa Yoroiya Ramen" is a Food activity on 2021-05-04 from 12:00 to 13:00 with notes "Ask for the counter seats" in the schedule

  Scenario: Looking for alternatives changes nothing
    Given the trip has a Food activity at "fake-daikokuya-tempura" on 2021-05-04 from 12:00 to 13:00 with notes "Ask for the counter seats"
    When I look for alternatives to "Daikokuya Tempura" because "Closed"
    Then "Daikokuya Tempura" is a Food activity on 2021-05-04 from 12:00 to 13:00 with notes "Ask for the counter seats" in the schedule

  Scenario: Replacing with an unknown place
    Given the trip has a Food activity at "fake-daikokuya-tempura" on 2021-05-04 from 12:00 to 13:00
    When I replace the place of "Daikokuya Tempura" with "fake-unknown"
    Then the response status is 400
    And the error detail is "Place not found."

  Scenario: Replacing without a place
    Given the trip has a Food activity at "fake-daikokuya-tempura" on 2021-05-04 from 12:00 to 13:00
    When I replace the place of "Daikokuya Tempura" with ""
    Then the response status is 400

  Scenario: Replacing the place of an unknown activity
    When I replace the place of an unknown activity with "fake-asakusa-yoroiya"
    Then the response status is 404
